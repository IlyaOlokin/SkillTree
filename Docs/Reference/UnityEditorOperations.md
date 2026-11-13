# Unity Editor operations

[Home](../Home.md) · [Editor and build tools](EditorAndBuildTools.md) · [Agent guide](../../AGENTS.md)

Follow the [live Editor connection rules](../../AGENTS.md#live-unity-editor)
before discovering or contacting the Editor. Use the applicable Unity tooling
instructions for the current interface. The tooling reference records known
Pipeline compatibility and readiness behavior.

## RunCommand-compatible tools

Use this template when the available Editor tool explicitly expects `IRunCommand`
and `ExecutionResult`. For the Unity CLI and the current Pipeline protocol, follow
the CLI tooling and compatibility notes for the installed versions.

### The Golden Template
```csharp
using UnityEngine;
using UnityEditor;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        // 1. Your logic here
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);

        // 2. Register changes for Undo/Redo and tracking
        result.RegisterObjectCreation(cube);

        // 3. Log the result
        result.Log("Created {0}", cube);
    }
}
```
### Rules for Success
1. **Class Name is Mandatory**: The class MUST be named `CommandScript`. Using any other name will cause a NullReferenceException or execution failure.
2. **Use `internal` Accessibility**: Always use `internal class CommandScript`. Using `public` will cause an "Inconsistent Accessibility" compilation error.
3. **Use the `result` Object**:
   - **Creation**: Use `result.RegisterObjectCreation(obj)` after creating objects.
   - **Modification**: Use `result.RegisterObjectModification(obj)` BEFORE changing properties.
   - **Deletion**: Use `result.DestroyObject(obj)` instead of `Object.DestroyImmediate`.
   - **Logging**:
     - `result.Log("Created {0}", obj)` - Log with object references using `{0}`, `{1}`, etc.
     - `result.LogWarning("Warning message")` - Log warnings
     - `result.LogError("Error message")` - Log errors
4. **Avoid Top-Level Statements**: Always wrap your code in the class structure above.

## Scoped Editor verification

Choose the smallest relevant check under the
[project verification scope](../../AGENTS.md#scope-and-verification).

- For scene or prefab visuals, inspect the affected object and capture the
  relevant view if appearance needs confirmation. Check colors, positions,
  scales, rotation, components and scene visibility as applicable.
- For C# or logic changes, check current compilation or Console errors using
  the available Editor tools. If a change also needs visual confirmation,
  check the Console before taking a screenshot.
- Verify a related batch with one representative check. For a multi-step task,
  check a phase when later work depends on that result.
- Correct straightforward in-scope issues revealed by verification. Ask when a
  material owner preference or missing information prevents a sound choice.
