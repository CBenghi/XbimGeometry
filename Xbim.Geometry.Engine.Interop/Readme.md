# Xbim.Geometry.Engine.Interop


XbimGeometry is part of the [Xbim Toolkit](https://github.com/xBimTeam). 

This package provides a high level interop layer encapsulating the functionality of the 
unmanaged Geometry Engine libraries.

## `IModel.Tag` and Compatibility Notes

`XbimGeometryEngine` no longer reads or mutates `IModel.Tag`. Host applications can assign any value to `IModel.Tag` before or after creating a geometry engine without any configuration flag.

- **Backward compatibility:** Existing callers using `model.GetTagValue<IXModelGeometryService>("ModelGeometryService", out var service)` continue to work transparently via a fallback to `ModelGeometryServiceRegistry.TryGet`. This covers reading only: a value stored in `Tag` under that key is still returned first, and `AddTagValue` or `RemoveTagValue` with `"ModelGeometryService"` no longer affect the engine (use `UnregisterModel` to unregister). For new code, prefer `XbimGeometryEngine.ModelService` when you hold the engine instance, or `ModelGeometryServiceRegistry.TryGet(model, out var service)` from `Xbim.Geometry.Abstractions`.
- **Direct `IModel.Tag` casts:** Code that directly casts `model.Tag` to `IDictionary<string, object>` to look up `"ModelGeometryService"` should switch to `XbimGeometryEngine.ModelService` or `ModelGeometryServiceRegistry.TryGet`.
- `IXModelExtensions` (`AddTagValue`, `GetTagValue`, `RemoveTagValue`) remain available if your application uses them for its own data.


