using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Metadata;

namespace Ventura.DataTemplates
{
    public class ViewCacheTemplate : IDataTemplate
    {
        private readonly Dictionary<object, Control> _cache = [];

        [Content]
        public Avalonia.Controls.Templates.DataTemplates AvailableTemplates { get; } = [];

        public Control? Build(object? param)
        {
            if (param == null) return null;

            // 命中缓存直接返回实例
            if (_cache.TryGetValue(param, out var existingView))
            {
                return existingView;
            }

            // 没命中则创建
            foreach (var dt in AvailableTemplates)
            {
                if (dt.Match(param))
                {
                    var view = dt.Build(param);
                    if (view != null)
                    {
                        view.DataContext = param;
                        _cache[param] = view;
                        return view;
                    }
                }
            }
            return new TextBlock
            {
                Text = "No Template Found"
            };
        }

        public bool Match(object? data) => data != null;
    }
}