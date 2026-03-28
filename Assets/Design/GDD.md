Treasure Train — One-Page GDD (Working)

Overview
- Working name: Treasure Train
- Genre: 2D pixel-art cooperative extraction (2–8 players)
- Style: 3/4 top-down graybox for prototype (no animations)
- Session model: run-based extraction; light cosmetic persistence only

High-level flow
- Train arrives/stops at a procedural zone.
- Players disembark (deploy window) to explore, loot, and improvise.
- Danger escalates (timer/closing map/enemies).
- Players must return to train before it departs; only items placed into defined train slots are secured.
- Team success/failure; no competitive score chasing.

Design pillars
- Emergent interactions through simple systems (tags, attachable parts)
- Controller-first, approachable controls (left thumbstick for movement+aiming)
- Chunky, tactile feedback (SFX/VFX polish later)
- Fast vertical-slice prototype: focus on social chaos and combo play

Key constraints (prototype)
- Left thumbstick only for movement and aiming (no right-stick aiming)
- Train inventory = players physically drop items into defined slots on the train (no menu)
- No emotes for now
- 2D pixel art graybox (no animations) during prototyping
- Keyboard supported as a backup input method (WASD / arrow keys)

MVP features
- Local player controller (controller-first), movement + facing via left stick
- Keyboard backup: WASD / arrow keys map to movement and facing for non-controller players
- Train object with visible fixed slots; players drop items into slots to secure them
- Player can carry at most one primary item (visible on player)
- Small loot pool (8–12 item prefabs) with simple tag-driven effects
- 3–5 procedural room types + 1–2 enemy types
- Extraction mechanic with clear audio/visual cues
- Host-authoritative networking (later)

Item/tag system (prototype)
- Item = prefab + tags[] + short descriptor
- Example tags: magnetic, heavy, anchored, spinning, flammable, drill, tether, boost, shielded
- Items enable emergent combos by interacting with environment, other items, or players
- Keep behavior tag-driven; avoid deep stats

Train-as-shared-base (prototype rules)
- Train contains N fixed visible slots (e.g., 6 slots)
- To secure an item, a player drops it into a slot on the train (no inventory UI)
- Slots are visible and show the item (item name label when player gets close)

Next immediate tasks
- Graybox prototype scene with movable player (left-stick only)
- Minimal player carry/drop interaction and train slot placeholders
- Playtest with friends and iterate on feel

Notes
- Keep systems small but composable: fewer systems, more interactions.
- Avoid persistent power progression during prototype.

(Keep this file as the canonical working GDD; I will update it as you change direction.)
