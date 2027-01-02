"""The places take their names from the story (Port Vardhan). Run once over world.json and the map painter; safe to run again."""
import json, re, pathlib
R = pathlib.Path(__file__).resolve().parents[3]; W = R / 'UnityGame/Assets/Game/Resources/World/world.json'
N = {
 'Metro Central': 'Neon Downtown', 'Skyline Peak': 'Vardhan Peak', 'Ridgeview Forest': 'Monsoon Forest', 'Sunset Cliffs': 'Golden Hour Cliffs', 'Palm Bay': 'Old Town', 'Harbor Front': 'The Harbour', 'Dust Ridge': 'Industrial East', 'Ravenwood': 'Meera Hill', 'The Fortress': 'The Island',
 'The Fortress gate': 'Island Gate', 'Summit Pass': 'Summit Pass', 'Harbor Yard': 'The Docks', 'Palm Point': 'Old Town Point', 'Fortress Ring': 'Island Circuit', 'Metro Loop': 'Neon Mile', 'Spine Run': 'Metro Pillars Run', 'Palm Mile': 'Old Town Slashes', 'Container Alley': 'Dockside Dash',
 'Lakeside Sprint': 'Lakeside Sprint', 'Sunset Dash': 'Golden Hour Dash', 'Dust Strip': 'Industrial Strip', 'Fortress Bridge': 'Causeway Drag', 'Metro General Hospital': 'Port Vardhan General', 'Palm Bay Hospital': 'Old Town Hospital', 'Velocity Medical Centre': 'Circuit Medical Centre', 'Skyline Rescue Post': 'Peak Rescue Post',
 'Metro High School': 'Downtown High School', 'Palm Bay School': 'Old Town School', 'Harbor Primary School': 'Harbour Primary School', 'Ravenwood University': 'Meera Hill University', 'Ravenwood Stadium': 'Meera Hill Stadium', 'Metro Ground': 'Downtown Ground', 'Palm Bay Ground': 'Old Town Ground',
 'Metro Police HQ': 'Port Vardhan Police HQ', 'Palm Bay Police': 'Old Town Police', 'East Highway Patrol': 'East Highway Patrol', 'Harbor Police': 'Harbour Police', 'Metro Fire Station': 'Downtown Fire Station', 'Palm Bay Fire Station': 'Old Town Fire Station',
 'Metro Garage': 'Vardhan Garage', 'Palm Bay Garage': 'Old Town Garage', 'Desert Garage': 'Industrial Garage', 'Car dealership': "Ria's Cars", 'Fortress Motors': 'Island Motors', 'Bike dealership': 'Nightjar Bikes', 'Dust Ridge Fuel': 'Industrial Fuel', 'Palm Fuel': 'Old Town Fuel', 'Metro Mall': 'Neon Mall',
 'Beachside Market': 'Old Town Market', 'Safe house': "Meera's safe house", 'Hill safe house': 'Factory safe house', 'City safe house': "Dev's safe house", 'Container Port': 'Port Vardhan Docks', 'Palm Bay Pier': 'Old Town Pier', 'Velocity Circuit': 'Rajan Vardhan Circuit' }
d = json.load(open(W)); n = 0
for p in d['places']:
    if p['name'] in N and p['name'] != N[p['name']]: p['name'] = N[p['name']]; n += 1
W.write_text(json.dumps(d, separators=(',', ':'), ensure_ascii=False) if '\n' not in W.read_text().strip() else json.dumps(d, indent=1, ensure_ascii=False)); print(n, 'places renamed')
f = R / 'tools/unity/world/paint_map.py'; t = f.read_text()
t = re.sub(r'^((?:PLACES = .*?\'\'\')?\w+\|)([^|\n]+)(\|)', lambda m: m[1] + N.get(m[2], m[2]) + m[3], t, flags=re.M); f.write_text(t)
f = R / 'tools/unity/world/roads.py'; t = f.read_text()
for a, b in N.items(): t = t.replace("'" + a.upper() + "'", "'" + b.upper() + "'")
f.write_text(t)
