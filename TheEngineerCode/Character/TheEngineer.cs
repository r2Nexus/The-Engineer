using BaseLib.Abstracts;
using BaseLib.Patches.UI;
using BaseLib.Utils;
using BaseLib.Utils.NodeFactories;
using TheEngineer.TheEngineerCode.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Combat;
using TheEngineer.TheEngineerCode.Cards.Attacks;
using TheEngineer.TheEngineerCode.Cards.Skills;
using TheEngineer.TheEngineerCode.Relics;
using TheEngineer.TheEngineerCode.Ui;

namespace TheEngineer.TheEngineerCode.Character;


public class TheEngineer : PlaceholderCharacterModel
{
    public const string CharacterId = "TheEngineer";

    public static readonly Color Color = new("#dec614");
    public override Color MapDrawingColor => new("#dec614");
    public override Color RemoteTargetingLineColor => new("fadd8c");
    public override Color RemoteTargetingLineOutline => Colors.Black;

    public override Color NameColor => Color;
    public override CharacterGender Gender => CharacterGender.Masculine;
    public override int StartingHp => 75;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<Strike>(),
        ModelDb.Card<Strike>(),
        ModelDb.Card<Strike>(),
        ModelDb.Card<Strike>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Scrap>(),
        ModelDb.Card<BuildTurret>(),
        ModelDb.Card<ManualLabor>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<PocketTurret>()
    ];
    
    public override string CustomVisualPath => "res://TheEngineer/scenes/model/engineer/engineer_character.tscn";
    public override string CustomMerchantAnimPath => "res://TheEngineer/scenes/model/engineer/engineer_merchant.tscn";
    public override string CustomCharacterSelectBg => "res://TheEngineer/scenes/character_select.tscn";
    public override string? CustomCharacterSelectIconPath => "res://TheEngineer/images/charui/select/character_select_engineer.png";

    public override string CustomCharacterSelectTransitionPath =>
        "res://TheEngineer/materials/engineer_transition.tres";

    public override CardPoolModel CardPool => ModelDb.CardPool<TheEngineerCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<TheEngineerRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<TheEngineerPotionPool>();

    /*  PlaceholderCharacterModel will utilize placeholder basegame assets for most of your character assets until you
        override all the other methods that define those assets.
        These are just some of the simplest assets, given some placeholders to differentiate your character with.
        You don't have to, but you're suggested to rename these images. */
    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    public override Color EnergyLabelOutlineColor =>
        new Color("#2b2418");
    public override string? CustomEnergyCounterPath =>
        "res://TheEngineer/scenes/engineer_energy_counter.tscn";
    
    public static readonly AddedNode<NEnergyCounter, EngineerMaterialCounter> MaterialCounterNode =
        new(parent =>
        {
            var counter = new EngineerMaterialCounter
            {
                Name = "EngineerMaterialCounter",
                MouseFilter = Control.MouseFilterEnum.Ignore
            };

            counter.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            counter.Position = Vector2.Zero;
            counter.Size = new Vector2(128, 128);
            //counter.ZIndex = 1;

            var visualScene = ResourceLoader.Load<PackedScene>(
                "res://TheEngineer/scenes/engineer_material_counter.tscn");

            var visual = visualScene.Instantiate<Control>();
            visual.Name = "Visual";
            visual.MouseFilter = Control.MouseFilterEnum.Ignore;

            counter.AddChild(visual);

            return counter;
        });

    public override int BaseOrbSlotCount => 4;
    public override string CustomIconTexturePath => "head.png".CharacterUiPath();
    public override string? CustomIconOutlineTexturePath => "head_outline".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_char_name_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "engin_marker.png".CharacterUiPath();
    
    public override RelicIconData CustomYummyCookie => new(
        "engineer_cookie.png".BigRelicImagePath(),
        "engineer_cookie.png".RelicImagePath(),
        "engineer_cookie_outline.png".RelicImagePath()
    );
    
    public override string? CustomArmPointingTexturePath =>
        "res://TheEngineer/images/charui/hands/engineer_hand_point.png";
    public override string? CustomArmRockTexturePath =>
        "res://TheEngineer/images/charui/hands/engineer_hand_rock.png";
    public override string? CustomArmPaperTexturePath =>
        "res://TheEngineer/images/charui/hands/engineer_hand_paper.png";
    public override string? CustomArmScissorsTexturePath =>
        "res://TheEngineer/images/charui/hands/engineer_hand_scisors.png";
    
    public override string? CustomRestSiteAnimPath =>
        "res://TheEngineer/scenes/engineer_rest_site.tscn";
}