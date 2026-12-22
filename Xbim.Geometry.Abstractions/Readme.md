# Xbim.Geometry.Abstractions


XbimGeometry is part of the [Xbim Toolkit](https://github.com/xBimTeam). 

This package provides a set of .NET interfaces for interacting with the underylying GeometryEngine
primitives, without taking a dependency on the C++/CLI implementation.

## Curve Discretization & Interactive Queries

`IXCurve` exposes native adaptive discretization (`Discretize` and `DiscretizeWithParameters`, returning `XCurveSample` pairs of `(IXPoint Point, double Parameter)`) alongside `GetPoint`, `GetFirstDerivative`, and `GetSecondDerivative` for runtime visualization and interactive alignment inspection.

## Model Geometry Service Registry

The geometry engine tracks the active `IXModelGeometryService` per `IModel` via `ModelGeometryServiceRegistry` (backed by a `ConditionalWeakTable<IModel, IXModelGeometryService>`) rather than `IModel.Tag`.

> **Breaking change:** `"ModelGeometryService"` is no longer stored in `IModel.Tag`. If your application previously retrieved the service via `model.GetTagValue<IXModelGeometryService>("ModelGeometryService", out var service)`, replace it with:
>
> ```csharp
> using Xbim.Geometry.Abstractions;
>
> if (ModelGeometryServiceRegistry.TryGet(model, out var service))
> {
>     // Use service
> }
> ```
>
> `ModelGeometryServiceRegistry` automatically unwraps `IfcStore` to its underlying `IModel` and does not prevent models from being garbage collected.


