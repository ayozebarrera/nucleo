# Unity 6.3 LTS — Breaking Changes

**Last verified:** 2026-02-13

This document tracks breaking API changes and behavioral differences between Unity 2022 LTS
(likely in model training) and Unity 6.3 LTS (current version). Organized by risk level.

## HIGH RISK — Will Break Existing Code

### Entities/DOTS API Complete Overhaul
**Versions:** Entities 1.0+ (Unity 6.0+)

```csharp
// ❌ OLD (pre-Unity 6, GameObjectEntity pattern)
public class HealthComponent : ComponentData {
    public float Value;
}

// ✅ NEW (Unity 6+, IComponentData)
public struct HealthComponent : IComponentData {
    public float Value;
}

// ❌ OLD: ComponentSystem
public class DamageSystem : ComponentSystem { }

// ✅ NEW: ISystem (unmanaged, Burst-compatible)
public partial struct DamageSystem : ISystem {
    public void OnCreate(ref SystemState state) { }
    public void OnUpdate(ref SystemState state) { }
}
```

**Migration:** Follow Unity's ECS migration guide. Major architectural changes required.

---

### Input System — Legacy Input Deprecated
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: Input class (deprecated)
if (Input.GetKeyDown(KeyCode.Space)) { }

// ✅ NEW: Input System package
using UnityEngine.InputSystem;
if (Keyboard.current.spaceKey.wasPressedThisFrame) { }
```

**Migration:** Install Input System package, replace all `Input.*` calls with new API.

---

### URP/HDRP Renderer Feature API Changes
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: ScriptableRenderPass.Execute signature
public override void Execute(ScriptableRenderContext context, ref RenderingData data)

// ✅ NEW: Uses RenderGraph API
public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
```

**Migration:** Update custom render passes to use RenderGraph API.

---

## MEDIUM RISK — Behavioral Changes

### Addressables — Asset Loading Returns
**Versions:** Unity 6.2+

Asset loading failures now throw exceptions by default instead of returning null.
Add proper exception handling or use `TryLoad` variants.

```csharp
// ❌ OLD: Silent null on failure
var handle = Addressables.LoadAssetAsync<Sprite>("key");
var sprite = handle.Result; // null if failed

// ✅ NEW: Throws on failure, use try/catch or TryLoad
try {
    var handle = Addressables.LoadAssetAsync<Sprite>("key");
    var sprite = await handle.Task;
} catch (Exception e) {
    Debug.LogError($"Failed to load: {e}");
}
```

---

### Physics — Default Solver Iterations Changed
**Versions:** Unity 6.0+

Default solver iterations increased for better stability.
Check `Physics.defaultSolverIterations` if you rely on old behavior.

---

## LOW RISK — Deprecations (Still Functional)

### UGUI (Legacy UI)
**Status:** Deprecated but supported
**Replacement:** UI Toolkit

UGUI still works but UI Toolkit is recommended for new projects.

---

### Legacy Particle System
**Status:** Deprecated
**Replacement:** Visual Effect Graph (VFX Graph)

---

### Old Animation System
**Status:** Deprecated
**Replacement:** Animator Controller (Mecanim)

---

## Platform-Specific Breaking Changes

### WebGL
- **Unity 6.0+**: WebGPU is now the default (WebGL 2.0 fallback available)
- Update shaders for WebGPU compatibility

### Android
- **Unity 6.0+**: Minimum API level raised to 24 (Android 7.0)

### iOS
- **Unity 6.0+**: Minimum deployment target raised to iOS 13

---

## Migration Checklist

When upgrading from 2022 LTS to Unity 6.3 LTS:

- [ ] Audit all DOTS/ECS code (complete rewrite likely needed)
- [ ] Replace `Input` class with Input System package
- [ ] Update custom render passes to RenderGraph API
- [ ] Add exception handling to Addressables calls
- [ ] Test physics behavior (solver iterations changed)
- [ ] Consider migrating UGUI to UI Toolkit for new UI
- [ ] Update WebGL shaders for WebGPU
- [ ] Verify minimum platform versions (Android/iOS)

---

**Sources:**
- https://docs.unity3d.com/6000.0/Documentation/Manual/upgrade-guides.html
- https://docs.unity3d.com/Packages/com.unity.entities@1.3/manual/upgrade-guide.html


---

## 6.3 → 6.6

**Last verified:** 2026-11-09

> **Coverage gap (2026-11-09):** sourced from the 6.4 and 6.5 *What's New* pages and
> the 6.6 announcement + 6.6 upgrade guide only. The 6.4 and 6.5 **upgrade guides were
> not fetched**, and the last ~3,000 characters of the 6.5 What's New page were not read.
> Treat any 6.4/6.5 change not listed here as NOT SOURCEABLE, not as absent.

### HIGH RISK — will break code
- **URP Compatibility Mode removed (6.4).** Custom URP render passes must use **Render Graph**; the `URP_COMPATIBILITY_MODE` scripting define is gone. (https://docs.unity.com/en-us/engine/6000.6/manual/whats-new/unity64)
- **Integer `InstanceID` APIs are compile errors (6.5)**, e.g. `Object.GetInstanceID`, `Resources.InstanceIDToObject`, `Selection.instanceIDs`. Use `EntityId` (8 bytes): never cast to/from `int`, never parse via `ToString`/`int.Parse`, never sort by it for creation order, never derive it from `Object.GetHashCode`. (https://docs.unity.com/en-us/engine/6000.6/manual/whats-new/unity64, https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65)
- **Obsolete GameObject/Component shortcuts removed (6.5):** `GameObject.rigidbody`, `GameObject.camera`, `Component.renderer`, `GameObject.AddComponent(string)`. Use `GetComponent<T>` / `AddComponent<T>`. (https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65)
- **Dynamic batching removed (6.6).** (https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66)
- **Rendering Debugger legacy state removed (6.6):** `DebugState`, `DebugState<T>` and its concrete types, legacy `DebugUIDrawer`, `DebugStateAttribute`, `LegacyStyles` are `[Obsolete(..., true)]`. Implement `ISerializedDebugDisplaySettings`; custom `DebugUI.Widget` implements `Create()` returning a `VisualElement`. (https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66)
- **UI Toolkit (6.6):** `DefaultEventSystem.LegacyInputProcessor` removed (`UIToolkitInputConfiguration.SetRuntimeInputBackend` calls are compile errors — delete them); UXML Factory/Traits removed — use `UxmlElement` / `UxmlAttribute`. (https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66)
- **Cinemachine 3 is a core package (6.6);** Cinemachine 2 projects auto-upgrade to a different API and data format. (https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66)

### MEDIUM RISK — behavioural changes
- **Play Mode does not reload the domain by default for new projects (6.6):** "reload scene only"; code is not reloaded and **static state is not reset**. (https://discussions.unity.com/t/unity-6-6-is-now-available/1735357)
- **Native `Dictionary<TKey,TValue>` serialization with `[SerializeField]` (6.6).** Migrating an existing wrapper field needs a manual data copy. (https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66)
- **Managed Code Variant (6.6):** default **Release** defines no diagnostic symbols, so Development Builds lose some diagnostics (SRP debug tools, Unity Physics integrity checks) unless **Checked** or **Debug** is selected. (https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66)
- **Render Pipeline Core no longer depends on Terrain (6.6):** add `com.unity.modules.terrain` if the project uses Terrain via URP. (https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66)
- **Texture Read/Write is no longer auto-enabled at build time** for Particle System Shape and Terrain Paint Detail; the build fails if it is missing (6.5). (https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65)
- **YAML word wrapping disabled (6.6);** expect unrelated YAML diffs. `serializeInlineMappingsOnOneLine` setter is a no-op. (https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66)
- **Editor log** now written to `<Project>/Logs/Editor.log` by default (6.5); `-useGlobalLog` reverts. (https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65)
- **Build Profiles** hides the classic platform list for new projects (6.4). (https://docs.unity.com/en-us/engine/6000.6/manual/whats-new/unity64)
- **Unity Accelerator** import-result caching off by default for new projects (6.5). (https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65)

### Platform — macOS / Metal
- macOS Editor is signed and notarized (6.5). Standalone support files moved out of `Unity.app` into a sibling `PlaybackEngines` directory (6.5). (https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65)
- macOS Player supports `CAMetalDisplayLink` (**Use MetalDisplayLink** player setting) (6.5). (https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65)
- On-tile post-processing (HDR, tone mapping, colour grading, vignette) avoids readbacks on Metal and Vulkan (6.5). (https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65)
- 6.4 and 6.6 pages: no macOS/Metal changes stated.
