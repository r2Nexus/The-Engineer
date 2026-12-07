using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BaseLib.Hooks;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using TheEngineer.TheEngineerCode.Cards.Attacks;

namespace TheEngineer.TheEngineerCode.Powers;

public sealed class OilPower : TheEngineerPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    private  IEnumerable<string> ExtraRunAssetPaths => NGroundFireVfx.AssetPaths;
    
    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead)
            return;

        if (!props.IsPoweredAttack())
            return;

        if (result.TotalDamage <= 0 || Amount <= 0)
            return;

        if (dealer != null)
        {
            var extraTrigger = dealer.Powers
                .OfType<LightOilPower>()
                .FirstOrDefault()?.Amount ?? 0;

            for (int i = 0; i < extraTrigger; i++)
            {
                if (Owner.IsDead)
                    return;

                await TriggerOil(
                    choiceContext, dealer, cardSource, false);
            }
        }

        if (Owner.IsDead)
            return;

        await TriggerOil(
            choiceContext,
            dealer,
            cardSource,
            spendOil: cardSource is not Liquefy);
    }
    
    public async Task<int> TriggerOil(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        CardModel? cardSource,
        bool spendOil = true)
    {
        int triggeredAmount = Amount;

        if (triggeredAmount <= 0)
            return 0;

        Flash();
        await Cmd.CustomScaledWait(0.1f, 0.2f);
        var room = NCombatRoom.Instance;

        room?.CombatVfxContainer.AddChildSafely(
            NGroundFireVfx.Create(Owner)!);

        await CreatureCmd.Damage(
            choiceContext,
            Owner,
            triggeredAmount,
            ValueProp.Unpowered | ValueProp.SkipHurtAnim,
            null,
            null);
        
        if (spendOil)
        {
            await PowerCmd.ModifyAmount(
                choiceContext,
                this,
                -triggeredAmount,
                dealer,
                cardSource, true);

            await PowerCmd.Apply<ResiduePower>(
                choiceContext,
                Owner,
                triggeredAmount,
                dealer,
                cardSource, true);
        }

        return spendOil ? triggeredAmount : 0;
    }
    
    private static readonly ShaderMaterial OilForecastMaterial = new()
    {
        Shader = GD.Load<Shader>(
            "res://TheEngineer/shaders/oil_forecast.gdshader")
    };

    public override IEnumerable<HealthBarForecastSegment>
        GetHealthBarForecastSegments(
            HealthBarForecastContext context)
    {
        int damage = Amount;

        if (damage <= 0)
            yield break;

        yield return new HealthBarForecastSegment(
            damage,
            new Color("ea37fb"),
            HealthBarForecastDirection.FromRight,
            order: 0,
            overlayMaterial: OilForecastMaterial);
    }
}