using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using TheEngineer.TheEngineerCode.Cards;

namespace TheEngineer.TheEngineerCode.Powers;

public class CopperPower : TheEngineerPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<CopperPower>(),
        HoverTipFactory.FromCard<Material>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [];
}