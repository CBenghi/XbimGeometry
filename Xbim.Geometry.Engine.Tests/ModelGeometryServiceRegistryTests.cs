using System.Runtime.CompilerServices;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xbim.Common;
using Xbim.Common.Step21;
using Xbim.Geometry.Abstractions;
using Xbim.Geometry.Abstractions.Extensions;
using Xbim.Geometry.Engine.Interop;
using Xbim.Geometry.Engine.Interop.Configuration;
using Xbim.Ifc;
using Xbim.Ifc4.GeometryResource;
using Xbim.Ifc4.Interfaces;
using Xbim.Ifc4.TopologyResource;
using Xbim.IO;
using Xbim.IO.Memory;
using Xunit;

namespace Xbim.Geometry.Engine.Tests
{
    public class ModelGeometryServiceRegistryTests
    {
        public static IEnumerable<object?[]> EngineVersionsAndTags()
        {
            var versions = new[] { XGeometryEngineVersion.V5, XGeometryEngineVersion.V6 };
            var tags = new object?[]
            {
                null,
                "my tag",
                new object(),
                new Dictionary<string, object> { ["appKey"] = 42 }
            };

            foreach (var version in versions)
            {
                foreach (var tag in tags)
                {
                    yield return new object?[] { version, tag };
                }
            }
        }

        [Theory]
        [MemberData(nameof(EngineVersionsAndTags))]
        public void MemoryModel_TagIsPreserved_ThroughCreateAndUnregister(XGeometryEngineVersion version, object? initialTag)
        {
            var model = new MemoryModel(new Ifc2x3.EntityFactoryIfc2x3());
            model.Tag = initialTag;

            var options = new GeometryEngineOptions { GeometryEngineVersion = version };
            var engine = new XbimGeometryEngine(model, NullLoggerFactory.Instance, options);

            model.Tag.Should().BeSameAs(initialTag);
            ModelGeometryServiceRegistry.TryGet(model, out var service).Should().BeTrue();
            service.Should().NotBeNull();

            engine.UnregisterModel(model);

            model.Tag.Should().BeSameAs(initialTag);
            ModelGeometryServiceRegistry.TryGet(model, out _).Should().BeFalse();
        }

        [Theory]
        [MemberData(nameof(EngineVersionsAndTags))]
        public void IfcStore_TagIsPreserved_AndUnwrappedLookupWorks(XGeometryEngineVersion version, object? initialTag)
        {
            using var store = IfcStore.Create(XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel);
            store.Tag = initialTag;

            var options = new GeometryEngineOptions { GeometryEngineVersion = version };
            var engine = new XbimGeometryEngine(store, NullLoggerFactory.Instance, options);

            store.Tag.Should().BeSameAs(initialTag);
            store.Model.Tag.Should().BeSameAs(initialTag);

            ModelGeometryServiceRegistry.TryGet(store, out var serviceFromStore).Should().BeTrue();
            ModelGeometryServiceRegistry.TryGet(store.Model, out var serviceFromInner).Should().BeTrue();
            serviceFromStore.Should().NotBeNull();
            serviceFromStore.Should().BeSameAs(serviceFromInner);

            engine.UnregisterModel(store);

            store.Tag.Should().BeSameAs(initialTag);
            ModelGeometryServiceRegistry.TryGet(store, out _).Should().BeFalse();
            ModelGeometryServiceRegistry.TryGet(store.Model, out _).Should().BeFalse();
        }

        [Fact]
        public void V5_SettingTagAfterEngineCreation_DoesNotBreakFaceOrWireCreation()
        {
            using var store = IfcStore.Create(XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel);
            IIfcPolyLoop polyLoop;
            IIfcPolyline polyline;

            using (var txn = store.BeginTransaction("Create test geometry"))
            {
                var p0 = store.Instances.New<IfcCartesianPoint>(p => p.SetXYZ(0, 0, 0));
                var p1 = store.Instances.New<IfcCartesianPoint>(p => p.SetXYZ(1000, 0, 0));
                var p2 = store.Instances.New<IfcCartesianPoint>(p => p.SetXYZ(1000, 1000, 0));
                var p3 = store.Instances.New<IfcCartesianPoint>(p => p.SetXYZ(0, 1000, 0));

                polyLoop = store.Instances.New<IfcPolyLoop>(loop =>
                {
                    loop.Polygon.Add(p0);
                    loop.Polygon.Add(p1);
                    loop.Polygon.Add(p2);
                    loop.Polygon.Add(p3);
                });

                polyline = store.Instances.New<IfcPolyline>(pl =>
                {
                    pl.Points.Add(p0);
                    pl.Points.Add(p1);
                    pl.Points.Add(p2);
                });

                txn.Commit();
            }

            var options = new GeometryEngineOptions { GeometryEngineVersion = XGeometryEngineVersion.V5 };
            var engine = new XbimGeometryEngine(store, NullLoggerFactory.Instance, options);

            // Overwrite Tag after engine creation
            store.Tag = "application-owned tag";

            var face = engine.CreateFace(polyLoop, NullLogger.Instance);
            face.Should().NotBeNull();
            face.IsValid.Should().BeTrue();

            var wire = engine.CreateWire(polyline, NullLogger.Instance);
            wire.Should().NotBeNull();
            wire.IsValid.Should().BeTrue();

            store.Tag.Should().Be("application-owned tag");
        }

        [Fact]
        public void V5_AfterUnregister_GetModelServiceThrowsDescriptiveException()
        {
            using var store = IfcStore.Create(XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel);
            IIfcPolyLoop polyLoop;

            using (var txn = store.BeginTransaction("Create test geometry"))
            {
                var p0 = store.Instances.New<IfcCartesianPoint>(p => p.SetXYZ(0, 0, 0));
                var p1 = store.Instances.New<IfcCartesianPoint>(p => p.SetXYZ(1000, 0, 0));
                var p2 = store.Instances.New<IfcCartesianPoint>(p => p.SetXYZ(1000, 1000, 0));

                polyLoop = store.Instances.New<IfcPolyLoop>(loop =>
                {
                    loop.Polygon.Add(p0);
                    loop.Polygon.Add(p1);
                    loop.Polygon.Add(p2);
                });

                txn.Commit();
            }

            var options = new GeometryEngineOptions { GeometryEngineVersion = XGeometryEngineVersion.V5 };
            var engine = new XbimGeometryEngine(store, NullLoggerFactory.Instance, options);
            engine.UnregisterModel(store);

            var act = () => engine.CreateFace(polyLoop, NullLogger.Instance);
            act.Should().Throw<InvalidOperationException>()
                .WithMessage("*No geometry engine is registered*");
        }

        [Fact]
        public void MultipleEnginesForSameModel_FirstRegisteredServiceWinsUntilUnregister()
        {
            var model = new MemoryModel(new Ifc2x3.EntityFactoryIfc2x3());
            var options = new GeometryEngineOptions { GeometryEngineVersion = XGeometryEngineVersion.V6 };

            var engine1 = new XbimGeometryEngine(model, NullLoggerFactory.Instance, options);
            ModelGeometryServiceRegistry.TryGet(model, out var firstService).Should().BeTrue();
            firstService.Should().BeSameAs(engine1.ModelService);

            var engine2 = new XbimGeometryEngine(model, NullLoggerFactory.Instance, options);
            ModelGeometryServiceRegistry.TryGet(model, out var afterSecond).Should().BeTrue();
            afterSecond.Should().BeSameAs(firstService);
            afterSecond.Should().NotBeSameAs(engine2.ModelService);

            engine1.UnregisterModel(model);
            ModelGeometryServiceRegistry.TryGet(model, out _).Should().BeFalse();
        }

        [Fact]
        public async Task TryRegister_IsThreadSafe_FirstOneWins()
        {
            var model = new MemoryModel(new Ifc2x3.EntityFactoryIfc2x3());
            var services = Enumerable.Range(0, 8)
                .Select(_ => new Moq.Mock<IXModelGeometryService>().Object)
                .ToArray();

            var results = new bool[services.Length];
            using var startGate = new ManualResetEventSlim(false);

            var tasks = services.Select((svc, idx) => Task.Run(() =>
            {
                startGate.Wait();
                results[idx] = ModelGeometryServiceRegistry.TryRegister(model, svc);
            })).ToArray();

            startGate.Set();
            await Task.WhenAll(tasks);

            results.Count(r => r).Should().Be(1);
            var winnerIndex = Array.IndexOf(results, true);
            ModelGeometryServiceRegistry.TryGet(model, out var registered).Should().BeTrue();
            registered.Should().BeSameAs(services[winnerIndex]);

            ModelGeometryServiceRegistry.Unregister(model).Should().BeTrue();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("my tag")]
        public void GetTagValue_ModelGeometryService_FallsBackToRegistryWithoutAlteringTag(object? initialTag)
        {
            using var store = IfcStore.Create(XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel);
            store.Tag = initialTag;

            var options = new GeometryEngineOptions { GeometryEngineVersion = XGeometryEngineVersion.V6 };
            var engine = new XbimGeometryEngine(store, NullLoggerFactory.Instance, options);

            store.GetTagValue("ModelGeometryService", out IXModelGeometryService? fromStore).Should().BeTrue();
            store.Model.GetTagValue("ModelGeometryService", out IXModelGeometryService? fromInner).Should().BeTrue();
            fromStore.Should().BeSameAs(engine.ModelService);
            fromInner.Should().BeSameAs(engine.ModelService);
            store.Tag.Should().BeSameAs(initialTag);

            engine.UnregisterModel(store);
            store.GetTagValue("ModelGeometryService", out IXModelGeometryService? afterUnregister).Should().BeFalse();
            afterUnregister.Should().BeNull();
            store.Tag.Should().BeSameAs(initialTag);
        }

        [Theory]
        [InlineData(XGeometryEngineVersion.V5)]
        [InlineData(XGeometryEngineVersion.V6)]
        public void MemoryModel_CanBeGarbageCollected_AfterEngineCreation(XGeometryEngineVersion version)
        {
            WeakReference weakModel = CreateMemoryModelAndEngine(version);

            for (int i = 0; i < 5 && weakModel.IsAlive; i++)
            {
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
                GC.WaitForPendingFinalizers();
            }

            weakModel.IsAlive.Should().BeFalse();
        }

        [Theory]
        [InlineData(XGeometryEngineVersion.V5)]
        [InlineData(XGeometryEngineVersion.V6)]
        public void IfcStore_CanBeGarbageCollected_AfterEngineCreation(XGeometryEngineVersion version)
        {
            WeakReference weakStore = CreateIfcStoreAndEngine(version);

            for (int i = 0; i < 5 && weakStore.IsAlive; i++)
            {
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
                GC.WaitForPendingFinalizers();
            }

            weakStore.IsAlive.Should().BeFalse();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference CreateMemoryModelAndEngine(XGeometryEngineVersion version)
        {
            var model = new MemoryModel(new Ifc2x3.EntityFactoryIfc2x3());
            var options = new GeometryEngineOptions { GeometryEngineVersion = version };
            var engine = new XbimGeometryEngine(model, NullLoggerFactory.Instance, options);
            ModelGeometryServiceRegistry.TryGet(model, out _).Should().BeTrue();
            return new WeakReference(model);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference CreateIfcStoreAndEngine(XGeometryEngineVersion version)
        {
            var store = IfcStore.Create(XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel);
            var options = new GeometryEngineOptions { GeometryEngineVersion = version };
            var engine = new XbimGeometryEngine(store, NullLoggerFactory.Instance, options);
            ModelGeometryServiceRegistry.TryGet(store, out _).Should().BeTrue();
            return new WeakReference(store);
        }
    }
}
