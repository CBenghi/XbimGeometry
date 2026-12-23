using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Xbim.Common;
using Xbim.Ifc;

namespace Xbim.Geometry.Abstractions
{
    /// <summary>
    /// Maintains a weak association between an <see cref="IModel"/> and its active <see cref="IXModelGeometryService"/>
    /// without storing state in <see cref="IModel.Tag"/>.
    /// </summary>
    /// <remarks>
    /// Registration is managed by the geometry engine: a service registers itself when it is created for a model,
    /// and <c>XbimGeometryEngine.UnregisterModel</c> removes it. Applications should only look a service up, with <see cref="TryGet"/>.
    /// </remarks>
    public static class ModelGeometryServiceRegistry
    {
        private static readonly ConditionalWeakTable<IModel, IXModelGeometryService> _services = new();

        /// <summary>
        /// Associates <paramref name="service"/> with <paramref name="model"/> if no service is currently registered for it.
        /// </summary>
        /// <remarks>
        /// Geometry engine infrastructure, not intended for application code. The first registered service wins until
        /// <see cref="Unregister"/> is called. The V5 engine requires the registered service to be its own
        /// <c>ModelGeometryService</c>: registering any other implementation before an engine is created for the model
        /// makes V5 face and wire building throw <see cref="InvalidOperationException"/>.
        /// </remarks>
        /// <returns><see langword="true"/> if <paramref name="service"/> was registered; <see langword="false"/> if a service was already registered.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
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
        /// <remarks>
        /// Geometry engine infrastructure, not intended for application code: use <c>XbimGeometryEngine.UnregisterModel</c>.
        /// The registration is removed whichever engine made it, so other engines still using the model lose their service
        /// for V5 face and wire building.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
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
