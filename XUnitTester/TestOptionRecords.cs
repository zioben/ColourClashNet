using ColourClashNet.Color.Transformation;
using ColourClashNet.Export;
using ColourClashNet.Export.Viewers;
using System.ComponentModel;
using Xunit;

namespace XUnitTester
{
    /// <summary>
    /// Checks on the option records shown by the PropertyGrid.
    /// </summary>
    public class TestOptionRecords
    {
        /// <summary>
        /// The PropertyGrid expands the option records (ExpandableObjectConverter): a browsable property whose type
        /// contains itself makes it recurse until the stack is exhausted (InsufficientExecutionStackException).
        /// </summary>
        [Fact]
        public void OptionRecords_HaveNoSelfContainingProperties()
        {
            var types = typeof(TransformOptions).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && (typeof(TransformOptions).IsAssignableFrom(t) || t == typeof(ExportOptions) || t == typeof(ViewerOptions)))
                .ToList();
            Assert.NotEmpty(types);
            foreach (var type in types)
                Walk(type, new List<Type>());

            static void Walk(Type type, List<Type> path)
            {
                Assert.False(path.Contains(type), $"{string.Join(" > ", path.Select(t => t.Name))} > {type.Name}: the PropertyGrid would recurse without end");
                path.Add(type);
                foreach (PropertyDescriptor property in TypeDescriptor.GetProperties(type))
                {
                    if (!property.IsBrowsable)
                        continue;
                    var propertyType = property.PropertyType;
                    if (typeof(TransformOptions).IsAssignableFrom(propertyType) || propertyType == typeof(ExportOptions) || propertyType == typeof(ViewerOptions))
                        Walk(propertyType, path);
                }
                path.RemoveAt(path.Count - 1);
            }
        }
    }
}
