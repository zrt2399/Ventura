using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;

namespace Ventura.ViewModels
{
    public class ViewModelLocator
    {
        private static readonly IServiceProvider _serviceProvider;

        static ViewModelLocator()
        {
            var services = new ServiceCollection();

            services.AddSingleton<MainViewModel>();

            _serviceProvider = services.BuildServiceProvider();
        }

        public static MainViewModel MainViewModel => GetInstance<MainViewModel>();

        public static T GetInstance<T>()
        {
            if (_serviceProvider == null)
            {
                throw new ArgumentNullException(nameof(_serviceProvider));
            }

            var service = _serviceProvider.GetService<T>();
            return service ?? throw new InvalidOperationException($"Service of type {typeof(T).Name} is not registered.");
        }

        public static IEnumerable<T> GetInstances<T>()
        {
            return _serviceProvider.GetServices<T>();
        }
    }
}