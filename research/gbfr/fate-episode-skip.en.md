# Fate Episode Skip conditions

[한국어](fate-episode-skip.md)

The Skip prompt and confirmation entry use different condition identifiers before and after a Fate Episode battle. During post-battle dialogue, an episode can remain incomplete even when the `0x02` flag used by the earlier dialogue path is already set. The playback phase, condition state and inversion, and progress record must be interpreted together.

## Target and observation method

- Windows x64 `granblue_fantasy_relink.exe`, PE file version `2.0.6`.
- Executable SHA-256: `4b3ace0fd03df5d3d08c6453e12df2279c6259abf7d2fb3622921fcbea775145`.
- Static analysis connects condition objects and branches; runtime observation relates their return values to changes in progress records. Structure and function names describe analytical roles rather than official symbols.
- The RVAs below are relative to the module load base and apply to this build.

## Dialogue phases and condition identifiers

**Static analysis and runtime observation:** The existing unread and pre-battle dialogue path uses playback phase `1` and condition state `0`. Post-battle book and illustration dialogue uses playback phase `2` and condition state `1`. Playback phase and condition state are separate fields.

| Dialogue path | Role | Condition identifier | state | invert |
|---|---|---|---:|---:|
| Existing dialogue | Skip prompt | `0x4EA41E80` | 0 | 0 |
| Existing dialogue | Confirmation entry | `0x635542C2` | 0 | 0 |
| Post-battle dialogue | Skip prompt allow branch | `0x241B3591` | 1 | 0 |
| Post-battle dialogue | Complementary prompt branch | `0x6A6E5D87` | 1 | 1 |
| Post-battle dialogue | Confirmation allow branch | `0x3F680589` | 1 | 0 |
| Post-battle dialogue | Complementary input branch | `0x37DA5A3E` | 1 | 1 |

The post-battle prompt identifiers form complementary branches in the static graph. The input conditions `0x37DA5A3E` and `0x3F680589` were observed executing. Handling the complementary branch preserves a consistent relationship with the allow branch. Condition identifiers are not addresses.

## Raw return values and inversion

**Static analysis:** The condition evaluator is at RVA `0x1D53970`; return-value normalization is at RVA `0x1F12970`. In this path, normalization exchanges results `2` and `3` when the condition object's invert field is `1`.

| invert | Raw evaluator change | Change after normalization |
|---:|---|---|
| 0 | `3 → 2` | `3 → 2` |
| 1 | `3 → 2` | `2 → 3` |

Changing raw `3` to `2` for both the positive and complementary conditions therefore produces complementary normalized results. This interpretation applies to the identified condition path, rather than establishing a contract for every condition in the game.

## Progress manager and records

**Static structure and implementation:** The target condition vtable is at RVA `0x5901748`; the progress manager pointer is at RVA `0x7C21C58`.

| Location | Role |
|---|---|
| Manager `+0x1B30` | Current Fate ID |
| Manager `+0x1B38` | Current playback phase |
| Manager `+0x1AE0` | Progress-map sentinel |
| Manager `+0x1AF0` | Bucket-array pointer |
| Manager `+0x1B08` | Bucket-selection mask |
| Node `+0x08` | Next-node pointer |
| Node `+0x10` | Fate ID key |
| Node `+0x18` | Record pointer |
| Record `+0x00` | Fate ID |
| Record `+0x04` | Progress flags |

The bucket is selected by `(Fate ID & mask) × 0x10`. Traversal starts at the bucket's `+0x08` pointer and uses `+0x00` as its final node. The implementation limits traversal to 256 nodes and compares the node key with the record ID. It rejects an override when the manager pointer, current ID, playback phase, or record values change.

## Post-battle progress flags

**Runtime observation:** In incomplete post-battle dialogue, playback phase was `2` and progress flags were `0x16`. Opening and canceling the confirmation dialog left `0x16` unchanged. Completing the dialogue through the game's existing skip-confirmation path changed it to `0x1E`. Completion persisted after restarting the game.

In `0x16`, bit `0x02` is already set while bit `0x08` is clear. The observed completion transition adds bit `0x08`. The condition-state `1` evaluator also checks that bit. Applying the earlier unread policy using only `0x02` consequently excludes this incomplete post-battle state.

## Mod override conditions

**Implementation policy:** The mod calls the original raw evaluator first. It returns `2` only when the original result is `3` and one of these combinations holds:

- Existing dialogue: playback phase `1`, state `0`, invert `0`, either existing identifier, and `(flags & 0x02) == 0`.
- Post-battle dialogue: playback phase `2`, state `1`, one of the four identified conditions with its matching invert value, and `(flags & 0x0A) == 0x02`.

The post-battle policy requires `0x02` to be set and `0x08` to be clear. A completed record with flags `0x1E` does not satisfy it. Both paths require a progress record matching a valid current Fate ID.

The hook changes condition return values. Canceling, reopening and confirming the dialog, ending the dialogue, and completing the episode use the existing game flow. The mod does not directly write completion flags or call reward functions.

## Build checks and callback lifetime

**Implementation policy:** The mod checks the executable SHA-256 and module bounds, then compares the evaluator's first seven bytes with `56 57 53 48 83 EC 30`. It does not install the hook when a check fails or the hook controller is unavailable.

Suspending the mod disables condition-result changes. It does not imply that an existing prompt is rebuilt. Complete module unloading during gameplay is unsupported so that the managed callback and trampoline remain alive.

## Structures affected by game updates

The executable identity, evaluator and normalization instructions and locations, condition vtable and fields, identifier-to-branch mappings, manager and record layouts, playback phases, and flag meanings are build-dependent. These relationships require renewed analysis after an update; a short matching code prefix alone cannot establish unchanged semantics.
