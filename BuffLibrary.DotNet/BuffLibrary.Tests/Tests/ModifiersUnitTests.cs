using BuffLibrary.Core;
using BuffLibrary.Core.Models;
using Xunit;

namespace BuffLibrary.Tests
{
    public class ModifiersUnitTests
    {
        [Fact]
        public void ApplyModifiers_NotCumulative_BehavesLikePython()
        {
            var attributes = new BuffAttributes.BuffableAttributes(new BuffContext());

            // +25 ATK
            var addMod = new Modifier(ModifierType.Add, 25, "atk");
            ModifierLogic.ApplyAttributesModification(attributes, new BuffModification(addMod));
            Assert.Equal(25, attributes["atk"]);

            // 100% Bonus Atk
            var pct = new Modifier(ModifierType.Multiply, 1.00, "atk");
            ModifierLogic.ApplyAttributesModification(attributes, new BuffModification(pct));
            Assert.Equal(50, attributes["atk"]);

            // 100% Bonus Atk Again
            ModifierLogic.ApplyAttributesModification(attributes, new BuffModification(pct));
            Assert.Equal(75, attributes["atk"]);
        }
    }
}
