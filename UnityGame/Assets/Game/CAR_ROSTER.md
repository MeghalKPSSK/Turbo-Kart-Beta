# Never Lift Rebels — 20-Car Roster (NFS Most Wanted style)

> **Trademark warning:** real car names below are an *internal reference* for proportions,
> stance and performance tiers only. Shipping with real brand names, badges, or
> recognisable trade-dress replicas is an IP/trademark risk (NFS licenses every car).
> For release: keep the silhouettes *inspired-by*, change badges/grilles/light signatures,
> and ship the lookalike names in the "Ship name" column. Do not put real names in-game.

Stats use the game's existing scale (speed / accel / handling / armour, ~1–6).
12 models exist today (`Assets/Game/Resources/Models/car_*.bytes` + matching `kit_`/`cabin_`);
8 are new Blender builds needed. Each new car also needs its kit + cabin variants to
match the existing pipeline (tools/unity/build_kits.py).

## Tier 1 — Starter / street (Blacklist 15–13 feel)
| # | Real reference | Ship name | Model | Status | Spd | Acc | Hnd | Arm | Notes |
|---|---|---|---|---|---|---|---|---|---|
| 1 | VW Golf GTI Mk5 | Pip GTi | car_pip | ✅ exists | 3 | 4 | 5 | 2 | FWD hatch starter |
| 2 | Chevrolet Cobalt SS | Vector RS | car_vector_gp | ✅ exists | 4 | 5 | 5 | 3 | compact coupe |
| 3 | Lexus IS 300 | Norden RX | car_norden | ✅ exists | 4 | 5 | 5 | 4 | sport sedan |
| 4 | Fiat Grande Punto | — | car_punto (new) | 🔨 build | 3 | 4 | 5 | 2 | smallest/cheapest |
| 5 | Mitsubishi Eclipse GT | — | car_eclipse (new) | 🔨 build | 4 | 4 | 4 | 3 | FWD coupe |

## Tier 2 — Tuner / muscle (Blacklist 12–9 feel)
| # | Real reference | Ship name | Model | Status | Spd | Acc | Hnd | Arm | Notes |
|---|---|---|---|---|---|---|---|---|---|
| 6 | Toyota Supra Mk4 | Kitsune R | car_kitsune | ✅ exists | 4 | 5 | 5 | 3 | JDM hero |
| 7 | Mazda RX-8 | — | car_rx8 (new) | 🔨 build | 4 | 4 | 6 | 2 | rotary, handling king |
| 8 | Audi TT 3.2 | — | car_tt (new) | 🔨 build | 4 | 5 | 5 | 3 | AWD coupe |
| 9 | Ford Mustang GT '05 | Emberline V8 | car_emberline_gp | ✅ exists | 4 | 5 | 5 | 4 | muscle |
| 10 | Dodge Charger '69/'71 style | Brigand 71 | car_brigand | ✅ exists | 4 | 5 | 2 | 5 | classic muscle, loose rear |
| 11 | Mitsubishi Lancer Evo VIII | — | car_evo (new) | 🔨 build | 5 | 5 | 5 | 3 | AWD rally |
| 12 | Subaru Impreza WRX STI | — | car_wrx (new) | 🔨 build | 5 | 5 | 5 | 3 | AWD rally rival |

## Tier 3 — Exotic / GT (Blacklist 8–4 feel)
| # | Real reference | Ship name | Model | Status | Spd | Acc | Hnd | Arm | Notes |
|---|---|---|---|---|---|---|---|---|---|
| 13 | Porsche Cayman S | Apex GT | car_apex_gp | ✅ exists | 5 | 4 | 4 | 3 | mid-engine balance |
| 14 | Mazda RX-7 FD | — | car_rx7 (new) | 🔨 build | 5 | 5 | 6 | 2 | light rotary exotic |
| 15 | Mercedes CLK 500 / S-Class coupe | Regent S8 | car_regent | ✅ exists | 5 | 4 | 3 | 5 | luxury GT, heavy |
| 16 | Aston Martin DB9 style GT | Halcyon GT | car_halcyon | ✅ exists | 5 | 5 | 4 | 3 | front-engine GT |
| 17 | Dodge Viper SRT-10 | — | car_viper (new) | 🔨 build | 6 | 5 | 3 | 4 | huge torque, tail-happy |
| 18 | Chevrolet Corvette C6 | Northstar S | car_northstar_gp | ✅ exists | 5 | 4 | 4 | 4 | low/wide V8 |

## Tier 4 — Supercar / hero (Blacklist 3–1 feel)
| # | Real reference | Ship name | Model | Status | Spd | Acc | Hnd | Arm | Notes |
|---|---|---|---|---|---|---|---|---|---|
| 19 | Lamborghini Gallardo/Murciélago | Tempest LM | car_tempest | ✅ exists | 6 | 5 | 4 | 2 | flagship exotic |
| 20 | BMW M3 GTR (MW hero car) | Bastion XR* | car_bastion | ✅ exists | 3→6 | 4→6 | 3→5 | 6 | *current model is SUV-shaped; hero car needs a widebody coupe rebuild — treat as the 8th build if silhouette matters |

Plus existing **Bastion XR** as the SUV/range-rover slot if #20 is rebuilt as the hero coupe.

## Traffic equivalents (models exist, rename/re-skin only)
| Model | Real-world equivalent | Role |
|---|---|---|
| traffic_hatch | VW Golf / Hyundai i20 class | city hatch |
| traffic_sedan | Toyota Camry / Honda Accord class | family sedan, taxi skin |
| traffic_estate | Skoda Octavia wagon class | estate |
| traffic_suv | Toyota Fortuner / Ford Explorer class | SUV |
| traffic_pickup | Ford F-150 / Hilux class | pickup |
| traffic_van | Ford Transit class | delivery van |
| traffic_truck | rigid box truck | heavy traffic |
| traffic_bus | city bus | bus |

## Police equivalents (by heat level)
| Heat | Real-world equivalent | Use model |
|---|---|---|
| 1–2 | Ford Crown Victoria / local patrol sedan | traffic_sedan + police livery (livery 4) |
| 3 | Dodge Charger Pursuit style | car_brigand/emberline shape + livery |
| 4 | Chevrolet Corvette C6 Interceptor (MW) | car_northstar_gp + livery |
| 5 | Lamborghini Gallardo Polizia / federal SUV roadblock | car_tempest + livery; car_bastion for roadblocks |

## What code can and cannot do
- **Code (done/in progress):** paint clearcoat/flake/pearl, glass, stance, rims/brakes,
  damage/crumple/part-shed, specs/tiers above, liveries, police/traffic skins.
- **Blender assets needed (cannot code into existence):** the 8 new car bodies + kits +
  cabins, hero-car widebody, real panel gaps/light clusters/grilles, interior detail.
  Each is a sculpt/export through the existing `tools/unity` pipeline, ~1.6–1.8 MB body
  + ~3.2 MB kit + cabin, matching current cars.
