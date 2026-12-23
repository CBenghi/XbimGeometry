# Xbim.Geometry.Abstractions


XbimGeometry is part of the [Xbim Toolkit](https://github.com/xBimTeam). 

This package provides a set of .NET interfaces for interacting with the underylying GeometryEngine
primitives, without taking a dependency on the C++/CLI implementation.

## Curve Discretization & Interactive Queries

`IXCurve` exposes native adaptive discretization (`Discretize` and `DiscretizeWithParameters`, returning `XCurveSample` pairs of `(IXPoint Point, double Parameter)`) alongside `GetPoint`, `GetFirstDerivative`, and `GetSecondDerivative` for runtime visualization and interactive alignment inspection.

## Model Geometry Service Registry

The geometry engine tracks the active `IXModelGeometryService` per `IModel` via `ModelGeometryServiceRegistry` (backed by a `ConditionalWeakTable<IModel, IXModelGeometryService>`) rather than mutating `IModel.Tag`. This keeps `IModel.Tag` free for host applications by default without requiring an opt-in configuration flag.

```csharp
using Xbim.Geometry.Abstractions;

if (ModelGeometryServiceRegistry.TryGet(model, out var service))
{
    // Use service
}
```

- **Backward compatibility:** For existing callers using `IXModelExtensions.GetTagValue<IXModelGeometryService>("ModelGeometryService", out var service)`, `GetTagValue` transparently falls back to `ModelGeometryServiceRegistry.TryGet` so no code changes are required. A value stored in `Tag` under that key is still returned first. Prefer `ModelGeometryServiceRegistry.TryGet` (or `XbimGeometryEngine.ModelService`) in new code.
- **Writing or removing the key:** `AddTagValue` and `RemoveTagValue` with `"ModelGeometryService"` no longer affect the engine. They neither change the service it uses nor unregister it; use `XbimGeometryEngine.UnregisterModel` to unregister.
- **Direct `IModel.Tag` casts:** Code that bypassed `IXModelExtensions` and cast `model.Tag` directly to `IDictionary<string, object>` to read `"ModelGeometryService"` must migrate to `ModelGeometryServiceRegistry.TryGet`.
- `ModelGeometryServiceRegistry` automatically unwraps `IfcStore` to its underlying `IModel` and does not prevent models from being garbage collected.


