# Changelog

All notable changes to this project should be documented in this file

## [Unreleased]

### Changed
- `XbimGeometryEngine` and `ModelGeometryService` no longer store the active `IXModelGeometryService` in `IModel.Tag` under the `"ModelGeometryService"` key; instead it is tracked in `ModelGeometryServiceRegistry` (`ConditionalWeakTable<IModel, IXModelGeometryService>`) ([#594](https://github.com/xBimTeam/XbimGeometry/issues/594)).
  - `IModel.Tag` is left untouched by default for host applications (any object type may be assigned before or after engine creation) without requiring any opt-in configuration flag.
  - **Backward compatibility (reading only):** `IXModelExtensions.GetTagValue<T>(model, "ModelGeometryService", out var service)` falls back to `ModelGeometryServiceRegistry.TryGet`, so existing callers that *read* the service with `GetTagValue` continue to work without code changes. A value stored in `Tag` under that key is still returned first. New code should prefer `ModelGeometryServiceRegistry.TryGet(model, out var service)` or `XbimGeometryEngine.ModelService`.
  - **Breaking (writing or removing the key):** `AddTagValue` and `RemoveTagValue` with the `"ModelGeometryService"` key no longer affect the engine. Adding a value does not change the service the engine uses, and removing it does not unregister the service: use `XbimGeometryEngine.UnregisterModel` instead.
  - **Breaking (direct cast only):** Code that bypassed `IXModelExtensions` and directly cast `IModel.Tag` to `IDictionary<string, object>` to read `"ModelGeometryService"` will no longer find the key in `Tag` and should migrate to `ModelGeometryServiceRegistry.TryGet` or `XbimGeometryEngine.ModelService`.
  - `IXModelExtensions` (`AddTagValue`, `GetTagValue`, `RemoveTagValue`) remain available for application use.
  - Legacy V5 lookups when no engine is registered for a model now throw `InvalidOperationException` instead of `Exception("Invalid use of Model.Tag property")`.

### Fixed
- Geometry engine no longer throws `XbimGeometryException` when `IModel.Tag` is already in use, nor breaks V5 meshing when `IModel.Tag` is overwritten after engine creation ([#594](https://github.com/xBimTeam/XbimGeometry/issues/594)).

## [v5.1.239] 2019-06-03

Candidate release for 5.1

### Changed
- AssemblyVersion changed to 5.1.0.0
- Faceted FaceSet re-implemented for better tolerances
- Threading model changed to avoid race conditions. Boolean Cut operations optimised
- Composite curve reimplemented to correctly handle polylines as edges
- Half space solid reimplemented with OCC MakeHalfSpaceSolid

### Added
- Support for IfcIndexedPolyCurve [#180](https://github.com/xBimTeam/XbimGeometry/issues/180) 
- Support for IfcPolygonalFaceSet [#106](https://github.com/xBimTeam/XbimGeometry/issues/106) 
- Support for 2D Polyline Curves

### Removed

### Fixed
- Access Violation cutting xBimSolid [#177](https://github.com/xBimTeam/XbimGeometry/issues/177) 
- Very large polygonal meshes causing handled to prevent Out of Memory and performance issues [#176](https://github.com/xBimTeam/XbimGeometry/issues/176) 
- Fix for some circular opening cutting issues [#178](https://github.com/xBimTeam/XbimGeometry/issues/178)
- Fix for hanging with near infinite solid extrusions [#160](https://github.com/xBimTeam/XbimGeometry/issues/160)
- Fix exceptions calculating grids [#95](https://github.com/xBimTeam/XbimGeometry/issues/95) [#135](https://github.com/xBimTeam/XbimGeometry/issues/135)
- Fix for zero grid bounding box
- Tolerance fixes in cutting - opening not being cut [#166](https://github.com/xBimTeam/XbimGeometry/issues/166)
- BooleanClippingResult not cut correctly - (5.0 regression) [#158](https://github.com/xBimTeam/XbimGeometry/issues/158)
- Fix for SurfaceBasedModels defined being as multiple models. Fix for imprecise planar wires [#73](https://github.com/xBimTeam/XbimGeometry/issues/73)
- Render IfcTriangulatedFaceSet correctly [#145](https://github.com/xBimTeam/XbimGeometry/issues/145) / [#167](https://github.com/xBimTeam/XbimGeometry/issues/167)
- Extruded area solids with compound profiles return a solid
- Fix for inacurately defined Polyloops that are not planar
- Fix for orientation of trimmed composite curve segments that are reversed
- IfcSweptDiskSolidPolygonal fixed for closed directrix
- XbimWire trim fixed for incorrect parameterisation
- IfcSectionedSpine fixed incorrect orientation error
- Handle errors caused by Solids with two coincidental faces
- Fix for trimming of compound curve wire
- Support faulty solids with zero volume
- Closed sweep for SweptSolid fixed
- Fix pipe maker tolerance issue
- Polygonal bounded half space corrected for potential boolean hangs with large extremes
- Edge start and end points fixed to handle null vertices
- Empty profile definition handled
- Polygonally bounded half-space extrusion limited to prevent boolean hangs
- Composite curve creation handles incorrect reverse segment definition

## [v5.0.163] 2018-12-17 Nuget Release

### Changed

### Added

### Removed

### Fixed
