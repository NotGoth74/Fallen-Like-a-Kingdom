AnomaliForge 3D - Unity Rigged Enemy & Boss Pack (Binary FBX 7.4)
=================================================================

Included Models (5 Humanoid + 2 Flying + 3 Final Bosses):
- shard_sentinel_rigged.fbx (Humanoid / Humanoid / 2.05m / Melee Claws)
- halberd_anomaly_rigged.fbx (Humanoid / Humanoid / 1.98m / Polearm Reach)
- spine_reaver_rigged.fbx (Humanoid / Humanoid / 1.92m / Dual Scythes)
- obelisk_warden_rigged.fbx (Humanoid / Humanoid / 2.25m / Heavy Maul)
- prism_wraith_rigged.fbx (Humanoid / Humanoid / 2.1m / Rift Shard)
- prism_moth_rigged.fbx (Flying / Generic / 1.85m / Laser / Projectiles)
- shrike_wyvern_rigged.fbx (Flying / Generic / 1.8m / Body Slam & Claws)
- abyssal_minotaur_rigged.fbx (Boss / Humanoid / 3.18m / Blight Blades & Horns)
- crimson_remnant_rigged.fbx (Boss / Humanoid / 2.65m / Crystallized Brawler Fists)
- blight_abomination_rigged.fbx (Boss / Humanoid / 2.88m / Infected Skewer Lance)

Unity Import Instructions:
1. Drag the .fbx files into your Unity project Assets/ folder.
2. Humanoid & Final Boss models:
   Rig tab -> Animation Type: Humanoid -> Create From This Model -> Apply.
   (Abyssal Minotaur includes 3 extra Tail bones that animate automatically.)
3. Flying models (Prism Moth, Shrike Wyvern):
   Rig tab -> Animation Type: Generic -> Root node: Root -> Apply.
   Prism Moth exposes a Muzzle bone socket for LineRenderer beams or projectile VFX.
4. Animation tab: Clips included are Idle, Walk/Fly, Attack, Hit.
   Enable Loop Time on Idle and Walk/Fly.
5. Materials tab: Each model uses 6 flat-shaded PBR material slots.