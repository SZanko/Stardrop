using Stardrop.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Stardrop.Tests
{
    [Trait(Traits.Category, Traits.Unit)]
    public sealed class MetaTests
    {
        [Fact]
        public void AllTestMethods_HaveUnitOrIntegrationCategoryTrait()
        {
            var testMethods = typeof(MetaTests).Assembly
                .GetTypes()
                .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Where(method => method.GetCustomAttributes(typeof(FactAttribute), inherit: true).Length > 0)
                .ToList();

            Assert.NotEmpty(testMethods);

            var offenders = testMethods
                .Where(method => !GetCategoryValues(method).Any(value => value == Traits.Unit || value == Traits.Integration))
                .Select(method => $"{method.DeclaringType?.FullName}.{method.Name}")
                .ToList();

            Assert.True(offenders.Count == 0, $"Tests without a Category trait of Unit or Integration: {string.Join(", ", offenders)}");
        }

        [Fact]
        public void TraitConstants_MatchFilterStrings()
        {
            // These literals are the contract for the pre-push hook (D-07) and the CI filter.
            Assert.Equal("Category", Traits.Category);
            Assert.Equal("Unit", Traits.Unit);
            Assert.Equal("Integration", Traits.Integration);
        }

        private static IEnumerable<string?> GetCategoryValues(MethodInfo method)
        {
            // xUnit v2's TraitAttribute keeps no readable name/value members, so read the constructor arguments.
            var attributes = method.GetCustomAttributesData().ToList();
            for (var type = method.DeclaringType; type is not null; type = type.BaseType)
            {
                attributes.AddRange(type.GetCustomAttributesData());
            }

            return attributes
                .Where(data => data.AttributeType == typeof(TraitAttribute) && data.ConstructorArguments.Count == 2)
                .Where(data => data.ConstructorArguments[0].Value as string == Traits.Category)
                .Select(data => data.ConstructorArguments[1].Value as string);
        }
    }
}
