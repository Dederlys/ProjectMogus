using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MiraAPI;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Options;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Profiles;
using ProjetMogus.Features.Roles;
using ProjetMogus.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.ModifierMenu;

/// <summary>
/// Onglet Modificateurs des réglages du mod, présenté comme l'onglet Rôles (demande de
/// l'utilisateur, 8 décembre 2026) : une ligne par modificateur avec son nombre, sa chance et une
/// roue, qui ouvre la page de ses autres réglages. Les décisions suivent <see cref="ModifierTabRules"/>.
/// </summary>
/// <remarks>
/// MiraAPI crée toujours ses lignes d'options dans l'onglet, cachées, et ne les montre qu'en
/// plaçant sa liste. On fait ce placement à sa place (<see cref="ModifierTabPatches"/>) : notre
/// liste d'abord, puis, derrière la roue, les lignes de MiraAPI du modificateur choisi. Si quelque
/// chose échoue, on lui rend la main et sa liste s'affiche comme avant.
/// </remarks>
public sealed class ModifierTab
{
    private const string RootName = "ProjetMogusModificateurs";

    // Valeurs de MiraAPI pour l'onglet Rôles et les autres réglages : mêmes places, mêmes tailles.
    private const int MaskLayer = 20;
    private const float Depth = -2f;
    private const float HeaderScale = 0.63f;
    private const float ListHeaderX = -0.44f;
    private const float ListRowX = -0.1f;
    private const float PageHeaderX = -0.903f;
    private const float PageRowX = 0.952f;
    private const float TextContrast = 4.5f;

    private static ModifierTab? _current;
    private static GameObject? _failedIn;

    private readonly GameObject _container;
    private readonly GameObject _root;
    private readonly GameObject _list;
    private readonly GameObject _page;
    private readonly CategoryHeaderMasked _pageTitle;
    private readonly List<Row> _rows;

    // Modificateur dont la page est ouverte, ou nul pour la liste. Un clic change seulement ces deux
    // champs ; l'affichage suit à l'image suivante, jamais pendant le traitement du clic par le jeu.
    private Row? _open;
    private bool _changed = true;

    private ModifierTab(GameOptionsMenu menu, GameObject container, GameObject root)
    {
        _container = container;
        _root = root;

        var groups = MenuState.Instance.CurrentMod.OptionGroups.Where(IsModifierGroup).Select(group => new Row(group));
        _rows = ModifierTabRules.Order(groups, row => row.Name);
        if (_rows.Count == 0) throw new InvalidOperationException("aucun groupe de réglages de modificateur");

        var roles = GameSettingMenu.Instance.RoleSettingsTab;

        // La liste reprend le repère de l'onglet Rôles : ses lignes tombent au même endroit de l'écran.
        _list = NewChild("Liste", root);
        var rolesSpace = roles.RoleChancesSettings.transform;
        var measured = container.transform.InverseTransformPoint(rolesSpace.position).x;
        var offset = ModifierTabRules.Offset(measured);
        var scale = ModifierTabRules.Scale(rolesSpace.lossyScale.x / container.transform.lossyScale.x);
        _list.transform.localPosition = new Vector3(offset, 0f, 0f);
        _list.transform.localScale = new Vector3(scale, scale, 1f);

        var header = NewHeader(menu, _list, TextKeys.MiraModifiers, MiraApiPlugin.DefaultHeaderColor, ListHeaderX, ModifierTabRules.Top);
        AddColumnTitles(roles, header);

        var canEdit = CanEdit();
        for (var index = 0; index < _rows.Count; index++)
        {
            var place = new Vector3(ListRowX, ModifierTabRules.ListRowY(index), Depth);
            BuildRow(roles.roleOptionSettingOrigin, _rows[index], place, canEdit);
        }

        _page = NewChild("Page", root);
        var back = NewHeader(menu, _page, TextKeys.ModifierMenuBack, MiraApiPlugin.DefaultHeaderColor, PageHeaderX, ModifierTabRules.Top);
        MakeClickable(menu, back, AddBackArrow(back), () => Show(null));
        _pageTitle = NewHeader(menu, _page, _rows[0].Group.GroupName, _rows[0].Group.GroupColor, PageHeaderX,
            ModifierTabRules.Top - ModifierTabRules.PageHeaderStep);

        // Une fois tout en place : ne rien laisser dépasser de la zone visible, ni au dessin ni au clic.
        ApplyMask(root);
        foreach (var button in root.GetComponentsInChildren<PassiveButton>(true)) button.ClickMask = menu.ButtonClickMask;

        ProjetMogusPlugin.Logger.LogInfo(
            $"Onglet Modificateurs : liste construite, {_rows.Count} lignes ({string.Join(" ; ", _rows.Select(row => row.Describe()))}). " +
            $"Décalage avec l'onglet Rôles : {offset:0.000} (mesuré {measured:0.000}), échelle {scale:0.00}" +
            (canEdit ? "." : ", sans boutons (pas hôte)."));
    }

    /// <summary>
    /// Place le contenu de l'onglet, à chaque image où il est affiché.
    /// </summary>
    /// <param name="end">Fin du contenu, dont MiraAPI tire la borne du défilement.</param>
    /// <returns>Faux si MiraAPI doit afficher sa propre liste (autre mod, ou échec ici).</returns>
    internal static bool Place(ref float end)
    {
        GameObject? container = null;
        try
        {
            // Menu en train de se fermer : MiraAPI appelle encore une fois, il n'y a plus rien à placer.
            if (GameSettingMenu.Instance == null || MenuState.Instance == null) return true;

            // Après un échec, plus d'essai dans ce menu : une seule erreur au journal.
            container = MenuState.Instance.CurrentContainer;
            if (container == null || container == _failedIn || !ProfileTabUi.IsOurPage()) return false;

            var menu = GameSettingMenu.Instance.GameSettingsTab;
            if (menu == null) return true;

            // Le menu est détruit à chaque fermeture : la liste est refaite à l'ouverture suivante.
            if (_current == null || _current._root == null || _current._container != container)
            {
                _current = null;
                _current = new ModifierTab(menu, container, NewChild(RootName, container));
            }

            end = _current.Update(menu);
            return true;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Onglet Modificateurs : affichage en lignes impossible, la liste de MiraAPI le remplace : {exception}");
            GiveUp(container);
            return false;
        }
    }

    /// <summary>L'onglet vient d'être ouvert : il commence par la liste, comme l'onglet Rôles.</summary>
    internal static void BackToList() => _current?.Show(null);

    private static void GiveUp(GameObject? container)
    {
        _current = null;
        _failedIn = container;
        if (container == null) return;

        var root = container.transform.Find(RootName);
        if (root != null) root.gameObject.SetActive(false);
    }

    // Même choix que MiraAPI : les réglages d'un modificateur, et les groupes rangés dans cet onglet
    // (les Amoureux, qui ne sont pas un modificateur de MiraAPI).
    private static bool IsModifierGroup(AbstractOptionGroup group) =>
        (group.ParentMenu == MenuCategory.Modifiers || typeof(BaseModifier).IsAssignableFrom(group.OptionableType))
        && group.GroupVisible();

    // Même condition que MiraAPI pour ses propres lignes.
    private static bool CanEdit() => AmongUsClient.Instance == null || AmongUsClient.Instance.AmHost;

    private void Show(Row? row)
    {
        _open = row;
        _changed = true;
    }

    private float Update(GameOptionsMenu menu)
    {
        var changed = _changed;
        if (changed)
        {
            _changed = false;
            SwitchView();
        }

        float end;
        if (_open != null)
        {
            end = PlaceOptions(_open);
        }
        else
        {
            foreach (var row in _rows) row.Refresh();
            end = ModifierTabRules.ListRowY(_rows.Count);
        }

        var scroller = menu.scrollBar;
        end = ModifierTabRules.ScrollEnd(end, scroller.GetYBounds().min);
        if (changed)
        {
            scroller.SetYBoundsMax(-end - ModifierTabRules.ScrollMargin);
            scroller.ScrollToTop();
        }

        return end;
    }

    private void SwitchView()
    {
        foreach (var option in _rows.SelectMany(row => row.Group.Children))
        {
            if (option.OptionBehaviour != null) option.OptionBehaviour.gameObject.SetActive(false);
        }

        _list.SetActive(_open == null);
        _page.SetActive(_open != null);
        if (_open == null) return;

        SetTitle(_pageTitle, _open.Group.GroupName, _open.Group.GroupColor);
        ProjetMogusPlugin.Logger.LogInfo($"Onglet Modificateurs : page « {_open.Name} » ouverte.");
    }

    // Les lignes sont celles de MiraAPI, qui les crée en plusieurs images : on prend celles qui existent.
    private static float PlaceOptions(Row row)
    {
        var index = 0;
        foreach (var option in row.Group.Children)
        {
            var line = option.OptionBehaviour;
            if (line == null) continue;

            var visible = !ModifierTabRules.IsOnRow(KeyOf(option)) && option.Visible();
            if (line.gameObject.activeSelf != visible) line.gameObject.SetActive(visible);
            if (!visible) continue;

            line.transform.localPosition = new Vector3(PageRowX, ModifierTabRules.PageRowY(index), Depth);
            index++;
        }

        return ModifierTabRules.PageRowY(index);
    }

    private static string? KeyOf(IModdedOption option) => option.ConfigDefinition?.Key;

    private void BuildRow(RoleOptionSetting origin, Row row, Vector3 place, bool canEdit)
    {
        var line = Object.Instantiate(origin, _list.transform);
        line.name = $"{RootName}.{row.Group.GetType().Name}";
        line.transform.localPosition = place;

        var color = row.Group.GroupColor;
        line.labelSprite.color = color;

        // Nom calé à gauche, à la place que lui donne MiraAPI : l'espace à sa gauche est celui de l'icône.
        var title = line.titleText;
        title.text = row.Name;
        title.color = TextColor(color);
        title.transform.localPosition = new Vector3(-0.25f, -0.2923f, 0f);
        title.horizontalAlignment = HorizontalAlignmentOptions.Left;
        AddIcon(line, row);

        // Copie avant de brancher les boutons − et + : la roue a son propre clic.
        if (row.HasGear) AddGear(line, row, color);

        Connect(line.CountMinusBtn, row, row.Amount, canEdit, up: false);
        Connect(line.CountPlusBtn, row, row.Amount, canEdit, up: true);
        Connect(line.ChanceMinusBtn, row, row.Chance, canEdit, up: false);
        Connect(line.ChancePlusBtn, row, row.Chance, canEdit, up: true);
        row.SetTexts(line.countText, line.chanceText);

        // Le composant du jeu suppose un rôle, et MiraAPI modifie ses fonctions : seuls les objets servent.
        Object.DestroyImmediate(line);
    }

    // Icône à gauche du nom, à la place et à la taille de celles de l'onglet Rôles. Elle aide seulement
    // à lire : sans elle, la ligne reste utilisable.
    private static void AddIcon(RoleOptionSetting line, Row row)
    {
        var image = MenuIcons.OfModifier(row.Group);
        var model = line.CountMinusBtn.transform.Find("ButtonSprite");
        if (image == null || model == null)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Onglet Modificateurs : pas d'icône pour « {row.Name} ».");
            return;
        }

        // Même matériau que les boutons de la ligne : l'icône est coupée comme eux au bord de la zone visible.
        var button = model.GetComponent<SpriteRenderer>();
        var icon = NewChild("Icône", line.gameObject).AddComponent<SpriteRenderer>();
        icon.sharedMaterial = button.sharedMaterial;
        icon.sortingLayerID = button.sortingLayerID;
        icon.sortingOrder = button.sortingOrder;
        icon.maskInteraction = button.maskInteraction;
        icon.sprite = image.LoadAsset();
        icon.transform.localScale = new Vector3(0.25f, 0.25f, 1f);
        icon.transform.localPosition = new Vector3(-1.3f, -0.3f, Depth);
    }

    // Un bouton sans option (nombre fixe) est caché, comme pour un rôle dont le nombre ne se règle pas.
    private static void Connect(GameOptionButton button, Row row, ModdedNumberOption? option, bool canEdit, bool up)
    {
        button.OnClick = new Button.ButtonClickedEvent();
        if (option == null || !canEdit)
        {
            button.gameObject.SetActive(false);
            return;
        }

        button.OnClick.AddListener((Action)(() => Change(row, option, up)));
        button.SetInteractable(true);
    }

    private static void Change(Row row, ModdedNumberOption option, bool up)
    {
        try
        {
            if (!CanEdit()) return;

            var isChance = ReferenceEquals(option, row.Chance);
            var step = isChance
                ? ModifierTabRules.ChanceStep(option.Increment, Input.GetKey(KeyCode.LeftShift))
                : option.Increment;
            var before = option.Value;
            option.SetValue(ModifierTabRules.Next(before, option.Min, option.Max, step, up), true);
            row.Refresh();
            ProjetMogusPlugin.Logger.LogInfo(
                $"Onglet Modificateurs : {row.Name}, {(isChance ? "chance" : "nombre")} {before:0} -> {option.Value:0}.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Onglet Modificateurs : réglage de « {row.Name} » impossible : {exception}");
        }
    }

    // Même roue que celle de MiraAPI dans l'onglet Rôles : une copie d'un bouton de la ligne.
    private void AddGear(RoleOptionSetting line, Row row, Color color)
    {
        var gear = Object.Instantiate(line.CountMinusBtn, line.transform);
        gear.name = "ConfigButton";
        gear.transform.localPosition = new Vector3(0.4473f, -0.3f, Depth);

        var sign = gear.transform.Find("Text_TMP");
        if (sign != null) Object.DestroyImmediate(sign.gameObject);
        if (gear.activeSprites != null) Object.DestroyImmediate(gear.activeSprites);

        var tint = TextColor(color);
        var sprite = gear.transform.Find("ButtonSprite").GetComponent<SpriteRenderer>();
        sprite.sprite = MiraAssets.Cog.LoadAsset();
        sprite.color = tint;
        gear.interactableColor = tint;
        gear.interactableHoveredColor = Color.white;

        gear.OnClick = new Button.ButtonClickedEvent();
        gear.OnClick.AddListener((Action)(() => Show(row)));
        gear.SetInteractable(true);
    }

    // Titres des colonnes « nombre » et « chance », pris à l'en-tête de l'onglet Rôles du jeu et
    // placés comme le fait MiraAPI. Ils aident seulement à lire : sans eux, la liste reste utilisable.
    private static void AddColumnTitles(RolesSettingsMenu roles, CategoryHeaderMasked header)
    {
        var origin = roles.categoryHeaderEditRoleOrigin.transform.Find("QuotaHeader");
        if (origin == null)
        {
            ProjetMogusPlugin.Logger.LogWarning("Onglet Modificateurs : titres des colonnes introuvables dans l'onglet Rôles.");
            return;
        }

        var titles = Object.Instantiate(origin, header.transform);
        titles.localScale = new Vector3(1.3f, 1.3f, 1.3f);
        titles.localPosition = new Vector3(0.7f, -0.82f, 0f);
        MoveChild(titles, "Chance Text", 4.3f);
        MoveChild(titles, "# Text", 1.9f);
        foreach (var background in new[] { "BlankLabel", "Chance Label", "# Label" })
        {
            var child = titles.Find(background);
            if (child != null) child.gameObject.SetActive(false);
        }

        titles.gameObject.SetActive(true);
    }

    private static void MoveChild(Transform parent, string name, float x)
    {
        var child = parent.Find(name);
        if (child != null) child.localPosition = new Vector3(x, 0.0993f, 0f);
    }

    // En-tête des groupes de réglages, avec l'habillage de MiraAPI.
    private static CategoryHeaderMasked NewHeader(GameOptionsMenu menu, GameObject parent, string key, Color color, float x, float y)
    {
        var header = Object.Instantiate(menu.categoryHeaderOrigin, parent.transform);
        header.transform.localScale = Vector3.one * HeaderScale;
        header.transform.localPosition = new Vector3(x, y, Depth);

        var background = header.Background;
        background.sprite = MiraAssets.CategoryHeader.LoadAsset();
        background.transform.localPosition = new Vector3(0.5f, -0.1833f, 0f);
        background.size = new Vector2(background.size.x + 1.5f, background.size.y);

        SetTitle(header, key, color);
        header.gameObject.SetActive(true);
        return header;
    }

    private static void SetTitle(CategoryHeaderMasked header, string key, Color color)
    {
        header.SetHeader(MiraLocaleManager.GetOrCreateLocaleString(key), MaskLayer);
        header.Background.color = color;
        header.Divider.color = color;
        header.Title.color = TextColor(color);
    }

    // Flèche de retour devant le texte : le bouton « mod suivant » de ce même menu, tourné vers la gauche.
    private static SpriteRenderer AddBackArrow(CategoryHeaderMasked header)
    {
        var space = header.transform;
        var background = header.Background;
        var size = ModifierTabRules.BackArrowSize(background.bounds.size.y / space.lossyScale.y);

        var title = header.Title;
        title.ForceMeshUpdate(true);
        var textLeft = space.InverseTransformPoint(title.transform.TransformPoint(title.textBounds.min)).x;

        // Même matériau que le bandeau : la flèche est coupée comme lui au bord de la zone visible.
        var arrow = NewChild("Flèche", header.gameObject).AddComponent<SpriteRenderer>();
        arrow.sharedMaterial = background.sharedMaterial;
        arrow.sortingLayerID = background.sortingLayerID;
        arrow.sortingOrder = background.sortingOrder + 1;
        arrow.maskInteraction = background.maskInteraction;
        arrow.sprite = MiraAssets.NextButton.LoadAsset();
        arrow.flipX = true;

        var scale = size / arrow.sprite.bounds.size.y;
        arrow.transform.localScale = new Vector3(scale, scale, 1f);
        arrow.transform.localPosition = new Vector3(textLeft + (size / 2f), space.InverseTransformPoint(background.bounds.center).y, -0.5f);

        // Le texte laisse sa place à la flèche.
        title.transform.localPosition += new Vector3(size * 1.3f, 0f, 0f);
        return arrow;
    }

    private static void MakeClickable(GameOptionsMenu menu, CategoryHeaderMasked header, SpriteRenderer arrow, Action onClick)
    {
        // Inactif pendant le montage : le bouton du jeu lit ses références dès son activation.
        var target = header.gameObject;
        target.SetActive(false);

        var zone = target.AddComponent<BoxCollider2D>();
        zone.size = new Vector2(7f, 0.7f);
        zone.offset = new Vector2(1.5f, -0.3f);

        var button = target.AddComponent<PassiveButton>();
        button.Colliders = new Il2CppReferenceArray<Collider2D>(new Collider2D[] { zone });
        button.ClickSound = menu.BackButton.GetComponent<PassiveButton>().ClickSound;
        // Un composant ajouté par le code n'a pas ses événements, que le jeu appelle sans vérifier.
        button.OnMouseOver = new UnityEvent();
        button.OnMouseOver.AddListener((Action)(() => arrow.sprite = MiraAssets.NextButtonActive.LoadAsset()));
        button.OnMouseOut = new UnityEvent();
        button.OnMouseOut.AddListener((Action)(() => arrow.sprite = MiraAssets.NextButton.LoadAsset()));
        button.OnClick = new Button.ButtonClickedEvent();
        button.OnClick.AddListener((Action)(() =>
        {
            // Le bouton disparaît sous la souris : sans cela, il reviendrait éclairé.
            arrow.sprite = MiraAssets.NextButton.LoadAsset();
            onClick();
        }));

        target.SetActive(true);
        button.SetButtonEnableState(true);
    }

    private static void ApplyMask(GameObject root)
    {
        foreach (var sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            sprite.material.SetInt(PlayerMaterial.MaskLayer, MaskLayer);
        }

        foreach (var text in root.GetComponentsInChildren<TextMeshPro>(true))
        {
            text.fontMaterial.SetFloat(ShaderID.StencilComp, 3f);
            text.fontMaterial.SetFloat(ShaderID.Stencil, MaskLayer);
        }
    }

    // Règle de MiraAPI : blanc sur la couleur par défaut, sinon une teinte lisible sur le fond.
    private static Color TextColor(Color background) =>
        background == MiraApiPlugin.DefaultHeaderColor ? Color.white : background.FindAlternateColor(TextContrast);

    private static GameObject NewChild(string name, GameObject parent)
    {
        var child = new GameObject(name) { layer = parent.layer };
        child.transform.SetParent(parent.transform, false);
        return child;
    }

    /// <summary>Un modificateur : ses options sur la ligne, et ce que la ligne affiche.</summary>
    private sealed class Row
    {
        private TextMeshPro? _countText;
        private TextMeshPro? _chanceText;
        private string? _shownCount;
        private string? _shownChance;

        public Row(AbstractOptionGroup group)
        {
            Group = group;
            Name = Texts.Get(group.GroupName);
            Amount = Find(ModifierTabRules.AmountKey);
            Chance = Find(ModifierTabRules.ChanceKey);
            HasGear = ModifierTabRules.HasGear(group.Children.Where(option => option.Visible()).Select(KeyOf));
        }

        public AbstractOptionGroup Group { get; }
        public string Name { get; }
        public ModdedNumberOption? Amount { get; }
        public ModdedNumberOption? Chance { get; }
        public bool HasGear { get; }

        public void SetTexts(TextMeshPro count, TextMeshPro chance)
        {
            _countText = count;
            _chanceText = chance;
        }

        /// <summary>
        /// Recopie les valeurs des options si elles ont changé, quelle qu'en soit la cause : bouton de
        /// la ligne, preset chargé, réglage reçu.
        /// </summary>
        public void Refresh()
        {
            Write(_countText, ModifierTabRules.CountText(Amount?.Value), ref _shownCount);
            Write(_chanceText, ModifierTabRules.ChanceText(Chance?.Value), ref _shownChance);
        }

        public string Describe() =>
            $"{Name} : nombre {ModifierTabRules.CountText(Amount?.Value)}{(Amount == null ? " fixe" : "")}, " +
            $"chance {(Chance == null ? "absente" : ModifierTabRules.ChanceText(Chance.Value))}, {(HasGear ? "roue" : "sans roue")}";

        private static void Write(TextMeshPro? text, string value, ref string? shown)
        {
            if (text == null || shown == value) return;

            text.text = value;
            shown = value;
        }

        private ModdedNumberOption? Find(string key) =>
            Group.Children.OfType<ModdedNumberOption>().FirstOrDefault(option => KeyOf(option) == key);
    }
}
