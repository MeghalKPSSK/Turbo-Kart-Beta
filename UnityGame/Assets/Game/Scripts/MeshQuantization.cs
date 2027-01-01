using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace PMW
{
    public struct MeshQuantizationInfo
    {
        public int vertexCount;
        public int sourceBytesPerVertex;
        public int quantizedBytesPerVertex;
        public float maximumPositionError;
        public long estimatedVertexBufferBytesSaved;
    }

    /// Creates a separate mesh with half-precision positions and preserved standard float attributes.
    public static class MeshQuantization
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Half3
        {
            public ushort x, y, z;

            public Half3(Vector3 value)
            {
                x = Mathf.FloatToHalf(value.x);
                y = Mathf.FloatToHalf(value.y);
                z = Mathf.FloatToHalf(value.z);
            }
        }

        public static Mesh CreateHalfPositionCopy(Mesh source, float maximumAllowedError, out MeshQuantizationInfo info)
        {
            info = default;
            if (!source) throw new ArgumentException("Select a source mesh.", nameof(source));
            if (float.IsNaN(maximumAllowedError) || float.IsInfinity(maximumAllowedError) || maximumAllowedError < 0)
                throw new ArgumentOutOfRangeException(nameof(maximumAllowedError), "The local-space error limit must be a finite, non-negative value.");
            if (!source.isReadable) throw new InvalidOperationException("The source mesh is not readable. Enable Read/Write in its import settings and reimport it.");
            if (source.vertexCount == 0) throw new InvalidOperationException("The source mesh has no vertices.");
            if (source.blendShapeCount != 0 || source.bindposes.Length != 0
                || source.HasVertexAttribute(VertexAttribute.BlendWeight)
                || source.HasVertexAttribute(VertexAttribute.BlendIndices))
                throw new InvalidOperationException("Skinned meshes and meshes with blend shapes are not supported.");

            var attributes = source.GetVertexAttributes();
            var hasNormal = false;
            var hasTangent = false;
            var uvDimension = 0;
            var sourceStreams = new bool[4];
            var sourceBytesPerVertex = 0;
            var hasPosition = false;

            foreach (var attribute in attributes)
            {
                if (attribute.stream < 0 || attribute.stream >= sourceStreams.Length)
                    throw new InvalidOperationException("The source mesh uses an unsupported vertex stream.");
                if (!sourceStreams[attribute.stream])
                {
                    sourceStreams[attribute.stream] = true;
                    sourceBytesPerVertex += source.GetVertexBufferStride(attribute.stream);
                }

                if (attribute.format != VertexAttributeFormat.Float32)
                    throw new InvalidOperationException("Only meshes whose supported vertex attributes use Float32 are accepted.");

                switch (attribute.attribute)
                {
                    case VertexAttribute.Position:
                        if (attribute.dimension != 3) throw new InvalidOperationException("The position attribute must have three components.");
                        hasPosition = true;
                        break;
                    case VertexAttribute.Normal:
                        if (attribute.dimension != 3) throw new InvalidOperationException("The normal attribute must have three components.");
                        hasNormal = true;
                        break;
                    case VertexAttribute.Tangent:
                        if (attribute.dimension != 4) throw new InvalidOperationException("The tangent attribute must have four components.");
                        hasTangent = true;
                        break;
                    case VertexAttribute.TexCoord0:
                        if (attribute.dimension < 2 || attribute.dimension > 4)
                            throw new InvalidOperationException("UV0 must have two, three, or four components.");
                        uvDimension = attribute.dimension;
                        break;
                    default:
                        throw new InvalidOperationException($"The {attribute.attribute} attribute is not supported by this quantizer.");
                }
            }

            if (!hasPosition) throw new InvalidOperationException("The source mesh has no position attribute.");

            var quantizedBytesPerVertex = 6 + (hasNormal ? 12 : 0) + (hasTangent ? 16 : 0) + uvDimension * 4;
            if (quantizedBytesPerVertex >= sourceBytesPerVertex)
                throw new InvalidOperationException("This mesh layout would not reduce vertex-buffer memory.");

            var vertices = source.vertices;
            var halfVertices = new Half3[vertices.Length];
            var maxError = 0f;
            for (var i = 0; i < vertices.Length; i++)
            {
                var vertex = vertices[i];
                if (!IsFinite(vertex.x) || !IsFinite(vertex.y) || !IsFinite(vertex.z))
                    throw new InvalidOperationException($"Vertex {i} contains a non-finite position.");

                var packed = new Half3(vertex);
                var decoded = new Vector3(Mathf.HalfToFloat(packed.x), Mathf.HalfToFloat(packed.y), Mathf.HalfToFloat(packed.z));
                if (!IsFinite(decoded.x) || !IsFinite(decoded.y) || !IsFinite(decoded.z))
                    throw new InvalidOperationException($"Vertex {i} is outside the representable half-float range.");

                var error = (decoded - vertex).magnitude;
                if (!IsFinite(error)) throw new InvalidOperationException($"Vertex {i} produced an invalid quantization error.");
                if (error > maxError) maxError = error;
                halfVertices[i] = packed;
            }

            if (maxError > maximumAllowedError)
                throw new InvalidOperationException($"Maximum local-space position error {maxError:G6} exceeds the allowed {maximumAllowedError:G6}.");

            var normals = hasNormal ? source.normals : null;
            var tangents = hasTangent ? source.tangents : null;
            var uv2 = uvDimension == 2 ? new List<Vector2>(vertices.Length) : null;
            var uv3 = uvDimension == 3 ? new List<Vector3>(vertices.Length) : null;
            var uv4 = uvDimension == 4 ? new List<Vector4>(vertices.Length) : null;
            if (uvDimension == 2) source.GetUVs(0, uv2);
            else if (uvDimension == 3) source.GetUVs(0, uv3);
            else if (uvDimension == 4) source.GetUVs(0, uv4);

            if ((hasNormal && normals.Length != vertices.Length) || (hasTangent && tangents.Length != vertices.Length)
                || (uvDimension == 2 && uv2.Count != vertices.Length)
                || (uvDimension == 3 && uv3.Count != vertices.Length)
                || (uvDimension == 4 && uv4.Count != vertices.Length))
                throw new InvalidOperationException("The source mesh has incomplete vertex attribute data.");

            var submeshIndices = new int[source.subMeshCount][];
            var submeshTopologies = new MeshTopology[source.subMeshCount];
            for (var i = 0; i < source.subMeshCount; i++)
            {
                submeshIndices[i] = source.GetIndices(i);
                submeshTopologies[i] = source.GetTopology(i);
            }

            var layout = new List<VertexAttributeDescriptor>(1 + (hasNormal ? 1 : 0) + (hasTangent ? 1 : 0) + (uvDimension > 0 ? 1 : 0))
            {
                new(VertexAttribute.Position, VertexAttributeFormat.Float16, 3, 0)
            };
            var nextStream = 1;
            var normalStream = hasNormal ? nextStream++ : -1;
            var tangentStream = hasTangent ? nextStream++ : -1;
            var uvStream = uvDimension > 0 ? nextStream : -1;
            if (hasNormal) layout.Add(new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3, normalStream));
            if (hasTangent) layout.Add(new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4, tangentStream));
            if (uvDimension > 0) layout.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, uvDimension, uvStream));

            var result = new Mesh { name = source.name + "_HalfPosition", indexFormat = source.indexFormat };
            var complete = false;
            try
            {
                result.SetVertexBufferParams(vertices.Length, layout.ToArray());
                result.SetVertexBufferData(halfVertices, 0, 0, vertices.Length, 0);
                if (hasNormal) result.SetVertexBufferData(normals, 0, 0, vertices.Length, normalStream);
                if (hasTangent) result.SetVertexBufferData(tangents, 0, 0, vertices.Length, tangentStream);
                if (uvDimension == 2) result.SetVertexBufferData(uv2.ToArray(), 0, 0, vertices.Length, uvStream);
                else if (uvDimension == 3) result.SetVertexBufferData(uv3.ToArray(), 0, 0, vertices.Length, uvStream);
                else if (uvDimension == 4) result.SetVertexBufferData(uv4.ToArray(), 0, 0, vertices.Length, uvStream);

                result.subMeshCount = submeshIndices.Length;
                for (var i = 0; i < submeshIndices.Length; i++)
                    result.SetIndices(submeshIndices[i], submeshTopologies[i], i, false);

                var bounds = source.bounds;
                bounds.Expand(maxError * 2f);
                result.bounds = bounds;
                info = new MeshQuantizationInfo
                {
                    vertexCount = vertices.Length,
                    sourceBytesPerVertex = sourceBytesPerVertex,
                    quantizedBytesPerVertex = quantizedBytesPerVertex,
                    maximumPositionError = maxError,
                    estimatedVertexBufferBytesSaved = (long)(sourceBytesPerVertex - quantizedBytesPerVertex) * vertices.Length
                };
                complete = true;
                return result;
            }
            finally
            {
                if (!complete && result)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(result);
                    else UnityEngine.Object.DestroyImmediate(result);
                }
            }
        }

        static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
