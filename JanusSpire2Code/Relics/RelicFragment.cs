using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;

namespace JanusSpire2.JanusSpire2Code.Relics;

public sealed class RelicFragment : JanusRelicModel
{
    private const int RequiredFragments = 3;

    public override RelicRarity Rarity => RelicRarity.Event;

    public override bool HasUponPickupEffect => true;

    public override async Task AfterObtained()
    {
        List<RelicFragment> fragments = Owner.Relics
            .OfType<RelicFragment>()
            .ToList();
        if (fragments.Count < RequiredFragments)
        {
            return;
        }

        foreach (RelicFragment fragment in fragments.Take(RequiredFragments))
        {
            await RelicCmd.Remove(fragment);
        }

        RelicModel randomRelic = RelicFactory.PullNextRelicForRewardFromFront(Owner).ToMutable();
        await RelicCmd.Obtain(randomRelic, Owner);
    }
}
