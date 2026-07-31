# Furi mod rules

- Keep the target framework at `netstandard2.0` for Furi's Mono runtime.
- Never edit or commit the game DLLs in `../lib/`.
- Inspect the exact target type, member name, signature and static/instance status
  in `furi_source_code` or `Assembly-CSharp.dll` before writing a Harmony patch.
- Keep behavior in narrow `[HarmonyPatch]` classes; do not copy game classes.
- Prefer `nameof` for accessible members and specify parameter types for overloads.
- Prefer Postfix/Prefix to Transpiler. A Prefix should return `false` only when the
  original behavior must intentionally be replaced.
- Build with `dotnet build PromenadeSpeedrunMode.csproj`; runtime behavior
  must still be checked in Furi and `BepInEx/LogOutput.log`.
