# Xbim.Geometry.Engine.Interop


XbimGeometry is part of the [Xbim Toolkit](https://github.com/xBimTeam). 

This package provides a high level interop layer encapsulating the functionality of the 
unmanaged Geometry Engine libraries.

## `IModel.Tag` and Migration Notes

`XbimGeometryEngine` no longer reads or mutates `IModel.Tag`. Host applications can assign any value to `IModel.Tag` before or after creating a geometry engine.

- **Breaking change:** Code that previously read `"ModelGeometryService"` from `IModel.Tag` (for example via `IXModelExtensions.GetTagValue`) will no longer find it there. Use `XbimGeometryEngine.ModelService` when you hold the engine instance, or `ModelGeometryServiceRegistry.TryGet(model, out var service)` from `Xbim.Geometry.Abstractions`.
- `IXModelExtensions` (`AddTagValue`, `GetTagValue`, `RemoveTagValue`) remain unchanged if your application uses them for its own data.


