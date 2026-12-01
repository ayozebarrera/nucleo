# Unity 6.3 LTS — Deprecated APIs

**Last verified:** 2026-02-13

Quick lookup table for deprecated APIs and their replacements.
Format: **Don't use X** → **Use Y instead**

---

## Input

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Input.GetKey()` | `Keyboard.current[Key.X].isPressed` | New Input System |
| `Input.GetKeyDown()` | `Keyboard.current[Key.X].wasPressedThisFrame` | New Input System |
| `Input.GetMouseButton()` | `Mouse.current.leftButton.isPressed` | New Input System |
| `Input.GetAxis()` | `InputAction` callbacks | New Input System |
| `Input.mousePosition` | `Mouse.current.position.ReadValue()` | New Input System |

**Migration:** Install `com.unity.inputsystem` package.

---

## UI

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Canvas` (UGUI) | `UIDocument` (UI Toolkit) | UI Toolkit is now production-ready |
| `Text` component | `TextMeshPro` or UI Toolkit `Label` | Better rendering, fewer draw calls |
| `Image` component | UI Toolkit `VisualElement` with background | More flexible styling |

**Migration:** UGUI still works, but UI Toolkit is recommended for new projects.

---

## DOTS/Entities

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `ComponentSystem` | `ISystem` (unmanaged) | Entities 1.0+ complete rewrite |
| `JobComponentSystem` | `ISystem` with `IJobEntity` | Burst-compatible |
| `GameObjectEntity` | Pure ECS workflow | No GameObject conversion |
| `EntityManager.CreateEntity()` (old signature) | `EntityManager.CreateEntity(EntityArchetype)` | Explicit archetype |
| `ComponentDataFromEntity<T>` | `ComponentLookup<T>` | Entities 1.0+ rename |

**Migration:** See Entities package migration guide. Major refactor required.

---

## Rendering

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `CommandBuffer.DrawMesh()` | RenderGraph API | URP/HDRP render passes |
| `OnPreRender()` / `OnPostRender()` | `RenderPipelineManager` callbacks | SRP compatibility |
| `Camera.SetReplacementShader()` | Custom render pass | Not supported in SRP |

---

## Physics

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Physics.RaycastAll()` | `Physics.RaycastNonAlloc()` | Avoid GC allocations |
| `Rigidbody.velocity` (direct write) | `Rigidbody.AddForce()` | Better physics stability |

---

## Asset Loading

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Resources.Load()` | Addressables | Better memory control, async loading |
| Synchronous asset loading | `Addressables.LoadAssetAsync()` | Non-blocking |

---

## Animation

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| Legacy Animation component | Animator Controller | Mecanim system |
| `Animation.Play()` | `Animator.Play()` | State machine control |

---

## Particles

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| Legacy Particle System | Visual Effect Graph | GPU-accelerated, more performant |

---

## Scripting

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `WWW` class | `UnityWebRequest` | Modern async networking |
| `Application.LoadLevel()` | `SceneManager.LoadScene()` | Scene management |

---

## Platform-Specific

### WebGL
| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| WebGL 1.0 | WebGL 2.0 or WebGPU | Unity 6+ defaults to WebGPU |

---

## Quick Migration Patterns

### Input Example
```csharp
// ❌ Deprecated
if (Input.GetKeyDown(KeyCode.Space)) {
    Jump();
}

// ✅ New Input System
using UnityEngine.InputSystem;
if (Keyboard.current.spaceKey.wasPressedThisFrame) {
    Jump();
}
```

### Asset Loading Example
```csharp
// ❌ Deprecated
var prefab = Resources.Load<GameObject>("Enemies/Goblin");

// ✅ Addressables
var handle = Addressables.LoadAssetAsync<GameObject>("Enemies/Goblin");
await handle.Task;
var prefab = handle.Result;
```

### UI Example
```csharp
// ❌ Deprecated (UGUI)
GetComponent<Text>().text = "Score: 100";

// ✅ TextMeshPro
GetComponent<TextMeshProUGUI>().text = "Score: 100";

// ✅ UI Toolkit
rootVisualElement.Q<Label>("score-label").text = "Score: 100";
```

---

**Sources:**
- https://docs.unity3d.com/6000.0/Documentation/Manual/deprecated-features.html
- https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/manual/Migration.html


---

## 6.3 → 6.6

**Last verified:** 2026-11-09

> **Coverage gap (2026-11-09):** sourced from the 6.4 and 6.5 *What's New* pages and
> the 6.6 announcement + 6.6 upgrade guide only. The 6.4 and 6.5 **upgrade guides were
> not fetched**, and the last ~3,000 characters of the 6.5 What's New page were not read.
> Treat any 6.4/6.5 change not listed here as NOT SOURCEABLE, not as absent.

| Don't use | Use instead | Since | Source |
|---|---|---|---|
| `InstanceID` / `Object.GetInstanceID` / `Resources.InstanceIDToObject` | `EntityId` | deprecated 6.4, compile error 6.5 | https://docs.unity.com/en-us/engine/6000.6/manual/whats-new/unity64, https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65 |
| URP Compatibility Mode / `URP_COMPATIBILITY_MODE` | Render Graph custom passes | removed 6.4 | https://docs.unity.com/en-us/engine/6000.6/manual/whats-new/unity64 |
| Built-In Render Pipeline | URP (supported through 6.7 LTS) | deprecated 6.5 | https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65 |
| Dynamic batching | SRP Batcher / GPU Resident Drawer / GPU instancing ("Choose a method for optimizing draw calls") | deprecated 6.5, removed 6.6 | https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65, https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66 |
| `GameObject.rigidbody`, `.camera`, `Component.renderer`, `AddComponent(string)` | `GetComponent<T>`, `AddComponent<T>` | removed 6.5 | https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65 |
| `InitializeOnLoad`, `InitializeOnLoadMethod`, `RuntimeInitializeOnLoad` (still supported) | `OnCodeInitializing` and related attributes (`Unity.Scripting.LifecycleManagement`) | recommended 6.5 | https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65 |
| `EditorApplication.playModeStateChanged` (still supported) | `OnEnteringPlayModeAttribute` / `OnExitingPlayModeAttribute` | recommended 6.5 | https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65 |
| `UNITY_64`, `DEVELOPMENT_BUILD` (warnings UAC0008/UAC0009; errors in 6.8) | `UNITY_ENABLE_CHECKS`, `UNITY_INCLUDE_INSTRUMENTATION`, `Debug.isDebugBuild`; Managed Code Variant | deprecated 6.6 | https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66 |
| `BuildOptions.ForceEnableAssertions` | `PlayerSettings.SetManagedCodeVariant(namedBuildTarget, ManagedCodeVariant.Checked)` | 6.6 | https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66 |
| `CoreBuildData.developmentBuild` (always `false`) | `CoreBuildData.useDiagnosticChecks` | 6.6 | https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66 |
| `DebugState*`, legacy `DebugUIDrawer`, `DebugStateAttribute`, `LegacyStyles` | `ISerializedDebugDisplaySettings`; `DebugUI.Widget.Create()` | removed 6.6 | https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66 |
| UXML Factory/Traits | `UxmlElement` + `UxmlAttribute` | removed 6.6 | https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66 |
| Progressive CPU Lightmapper | Unity Compute Light Baker or Progressive GPU Lightmapper | deprecated 6.6 | https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66 |
| OptiX denoiser | OIDN | deprecated 6.5, removed 6.7 | https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65 |
| `LowLevelPhysics2D` (`UnityEngine.LowLevelPhysics2D`) | `PhysicsCore2D` (`Unity.U2D.Physics`) | renamed 6.5 | https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65 |

**Attribute namespaces (primary evidence, 2026-11-09).** Verified in the installed 6000.6.8f1 XML docs (`Unity.app/Contents/Resources/Scripting/Managed/UnityEngine/UnityEngine.CoreModule.xml` and `Managed/UnityEngine.xml`), not in the What's New pages. They qualify the `OnEnteringPlayModeAttribute` / `OnExitingPlayModeAttribute` and `OnCodeInitializing` rows above:
- `UnityEngine.OnEnteringPlayModeAttribute` (CoreModule): "Marks a static method as a callback to be invoked when entering Play mode."
- `UnityEngine.OnExitingPlayModeAttribute` (CoreModule): "Marks a static method as a callback to be invoked when exiting Play mode."
- `Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanupAttribute`: "Prevents static variables from being automatically reset on entering or exiting Play mode with domain reload disabled."
- `Unity.Scripting.LifecycleManagement.OnCodeLoadedAttribute`: "Marks a static method as a callback that Unity invokes after it loads code at startup or after a code reload."

The two Play Mode attributes live in `UnityEngine`, **not** in `Unity.Scripting.LifecycleManagement` (which holds the `OnCode*` and `*AutoStaticsCleanup` attributes). Their callback timing relative to scene load and `Awake` is not documented (NOT SOURCEABLE).
