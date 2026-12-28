// What this browser can draw, found out by trying. Some phones and in-app browsers have no 3D
// graphics, or have it but cannot draw into the high-range buffers the film effects need.
let found = null;

export function graphicsSupport() {
    if (found) return found;
    found = { webgl: false, film: false };
    try {
        const canvas = document.createElement('canvas');
        canvas.width = canvas.height = 4;
        const gl = canvas.getContext('webgl2');
        if (!gl) return found;
        found.webgl = true;
        found.film = drawsHighRange(gl);
        gl.getExtension('WEBGL_lose_context')?.loseContext();
    } catch { /* treated as not available */ }
    return found;
}

// Clears a multisampled half-float buffer to a colour, resolves it and reads it back.
function drawsHighRange(gl) {
    if (!gl.getExtension('EXT_color_buffer_float') && !gl.getExtension('EXT_color_buffer_half_float')) return false;
    const many = gl.createFramebuffer();
    const buffer = gl.createRenderbuffer();
    gl.bindRenderbuffer(gl.RENDERBUFFER, buffer);
    gl.renderbufferStorageMultisample(gl.RENDERBUFFER, Math.min(4, gl.getParameter(gl.MAX_SAMPLES)), gl.RGBA16F, 4, 4);
    gl.bindFramebuffer(gl.FRAMEBUFFER, many);
    gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.RENDERBUFFER, buffer);
    if (gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) return false;
    gl.clearColor(1, 0.5, 0.25, 1);
    gl.clear(gl.COLOR_BUFFER_BIT);
    const one = gl.createFramebuffer();
    const texture = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, texture);
    gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA16F, 4, 4);
    gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, one);
    gl.framebufferTexture2D(gl.DRAW_FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, texture, 0);
    if (gl.checkFramebufferStatus(gl.DRAW_FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) return false;
    gl.blitFramebuffer(0, 0, 4, 4, 0, 0, 4, 4, gl.COLOR_BUFFER_BIT, gl.NEAREST);
    gl.bindFramebuffer(gl.FRAMEBUFFER, one);
    const pixel = new Float32Array(4);
    gl.readPixels(1, 1, 1, 1, gl.RGBA, gl.FLOAT, pixel);
    return gl.getError() === gl.NO_ERROR && pixel[0] > 0.8;
}

// Whether the picture just drawn on the canvas is (almost) entirely black. Call it in the same
// task as the drawing. Reads a few thin rows, which costs next to nothing.
const ROWS = [0.12, 0.3, 0.5, 0.68, 0.86];
let row = new Uint8Array(0);
export function pictureIsBlack(renderer, limit = 0.95) {
    const gl = renderer.getContext();
    if (gl.isContextLost()) return true;
    const width = gl.drawingBufferWidth, height = gl.drawingBufferHeight;
    if (width < 8 || height < 8) return false;
    if (row.length < width * 4) row = new Uint8Array(width * 4);
    renderer.setRenderTarget(null);
    let black = 0;
    let seen = 0;
    for (const at of ROWS) {
        gl.readPixels(0, Math.floor(height * at), width, 1, gl.RGBA, gl.UNSIGNED_BYTE, row);
        for (let x = 0; x < width; x += 7) {
            seen += 1;
            if (row[x * 4] < 9 && row[x * 4 + 1] < 9 && row[x * 4 + 2] < 9) black += 1;
        }
    }
    return black / seen > limit;
}

// Phones: no texture is stored larger than `limit` pixels a side. Three.js shrinks what is
// larger as it uploads it.
let detail = 0;
export function limitTextures(renderer, limit) {
    // Bumps, shine and lit windows need less than the colours do.
    detail = limit ? limit / 2 : 0;
    if (limit) renderer.capabilities.maxTextureSize = Math.min(limit, renderer.capabilities.maxTextureSize);
}

export const detailMap = (image) => (detail ? shrink(image, detail) : image);

// A smaller copy of an image (a canvas), for things that go through other paths.
export function shrink(image, width) {
    if (!width || image.width <= width) return image;
    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = Math.round((image.height * width) / image.width);
    canvas.getContext('2d').drawImage(image, 0, 0, canvas.width, canvas.height);
    return canvas;
}
