INDUSTRIAL HAZARD BANDS - Which Way Is Down

Stop Play mode and import the entire package into the current Unity URP project.
Open Tools > Visual Refinement > Hazard Stripes on Blocks and Walls.
Click Apply Hazard Bands. Inspect the result, then save with Cmd+S.

The tool adds worn yellow/black diagonal bands along the lower sides of active
Block_, Platform_, and PlatformRounded_ meshes in the active scene. The stripes
are clipped to the original mesh surface, including round platforms. Existing
concrete remains visible on the tops and most of the sides.

Wall_Left and Wall_Right can receive a horizontal band, panel seams, and bolts.
The Wall_Passage_ doorway receives a band while retaining its existing material.
Some levels disable those old wall objects. To decorate a different active wall,
select that wall in the Scene view or Hierarchy, then click
Panel / Stripe Selected Walls in the tool window. The optional Dark wall material
field defaults to Refined_WallConcrete if it exists.

The optional thinner-cyan setting changes only lines under CyanEdges_Auto to 0.018.
The package updates the earlier cyan tool so it ignores the new hazard overlays.

The bands add MeshRenderers using the original shared meshes, a URP shader,
and a small visual-settings component. They add no colliders and do not move or
resize gameplay objects. The local mapping moves with platforms and gravity
rotation. No per-frame Update loop or imported-model Read/Write changes are used.

Re-running the button replaces its own HazardBand_Auto children. Edit > Undo
reverses the scene operation. The generated shared material remains in
Assets/Materials/VisualRefinement/Industrial_HazardStripes.mat; you can change its
yellow, black, and wear settings. Save and commit it with the scene and package
source files so teammates receive the same result.

Shader: Assets/Materials/IndustrialHazardBand.shader
Visual component: Assets/Scripts/IndustrialHazardBand.cs
Editor tool: Assets/Editor/IndustrialHazardBandsEditor.cs
Updated cyan tool: Assets/Editor/CyanEdgesAllBlocks.cs

Validation: C# syntax, shader structure, local projection math for rotated/scaled
objects, closed rounded stripe phase, and package contents were checked outside
Unity. This environment cannot compile or preview Unity shaders. Test in your
project before committing; if a shader appears pink, inspect the Unity Console.

FIXED IMPORT: all files go directly into existing Editor, Scripts, and Materials folders. No folder entries are included.
