using System;
using System.Runtime.CompilerServices;
using Xbim.Common;
using Xbim.Ifc;

namespace Xbim.Geometry.Abstractions
{
    /// <summary>
    /// Maintains a weak association between an <see cref="IModel"/> and its active <see cref="IXModelGeometryService"/>
    /// without storing state in <see cref="IModel.Tag"/>.
    /// </summary>
    public static class ModelGeometryServiceRegistry
    {
        private static readonly ConditionalWeakTable<IModel, IXModelGeometryService> _services = new();

        /// <summary>
        /// Associates <paramref name="service"/> with <paramref name="model"/> if no service is currently registered for it.
        /// </summary>
        /// <returns><see langword="true"/> if <paramref name="service"/> was registered; <see langword="false"/> if a service was already registered.</returns>
        public static bool TryRegister(IModel model, IXModelGeometryService service)
        {
            if (model is null)
                throw new ArgumentNullException(nameof(model));
            if (service is null)
                throw new ArgumentNullException(nameof(service));

            var key = UnwrapModel(model);
            if (_services.TryGetValue(key, out _))
                return false;

            var registered = _services.GetValue(key, _ => service);
            return ReferenceEquals(registered, service);
        }

        /// <summary>
        /// Gets the <see cref="IXModelGeometryService"/> registered for <paramref name="model"/>, if any.
        /// </summary>
        public static bool TryGet(IModel model, out IXModelGeometryService? service)
        {
            if (model is null)
            {
                service = null;
                return false;
            }

            return _services.TryGetValue(UnwrapModel(model), out service);
        }

        /// <summary>
        /// Removes any registered <see cref="IXModelGeometryService"/> for <paramref name="model"/>.
        /// </summary>
        public static bool Unregister(IModel model)
        {
            if (model is null)
                return false;

            return _services.Remove(UnwrapModel(model));
        }

        private static IModel UnwrapModel(IModel model)
        {
            if (model is IfcStore ifcStore && ifcStore.Model != null)
            {
                return ifcStore.Model;
            }

            return model;
        }
    }
}
