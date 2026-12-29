using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

public partial class IntrusiveNotification : TextureRect
{
    public string Message = "Text goes here";

    public List<string> MessagePages = [];

    public int CurrentPage { get; private set; } = 0;

    public bool Shown = false;

    public Dictionary<string, Button> Options = [];

    private readonly PackedScene template = GD.Load<PackedScene>("res://prefabs/intrusive_notification.tscn");

    [Export]
    private RichTextLabel msgLabel;

    [Export]
    private HBoxContainer buttonContainer;

    [Export]
    private Button buttonTemplate;

    [Export]
    private Button flatButtonTemplate;

    [Export]
    private PanelContainer textHolder;

    [Export]
    private MarginContainer textMarginContainer;

    private SpeechBubblePosition bubblePos;

    private string catPath;

    private Texture2D catTexture;

    private bool skipTranslation;

    private Tween typingAnim;

    public IntrusiveNotification() { }

    public IntrusiveNotification(string msg, float x, float y, SpeechBubblePosition bubblePosition, int cat = 0, bool skipTranslation = false)
    {
        util.Misc.CopyReference(this, template.Instantiate<IntrusiveNotification>());

        Message = msg;
        MessagePages.Add(Message);
        Position = new Vector2(x, y);

        catPath = ResourceLoader.Exists($"res://textures/ui/cat{cat}.png") ? $"res://textures/ui/cat{cat}.png" : "res://textures/ui/cat0.png";
        bubblePos = bubblePosition;
        this.skipTranslation = skipTranslation;

        catTexture = GD.Load<Texture2D>(catPath);

        SceneManager.Root.CallDeferred("add_child", this);
    }

    public override void _Ready()
    {
        if (skipTranslation)
        {
            AutoTranslateMode = AutoTranslateModeEnum.Disabled;
            TooltipAutoTranslateMode = AutoTranslateModeEnum.Disabled;
        }

        msgLabel.VisibleRatio = 0;
        msgLabel.Text = Message;
        Texture = catTexture;

        textHolder.GuiInput += skipTypingAnimation;
        textHolder.AnchorLeft = bubblePos.AnchorLeft;
        textHolder.AnchorRight = bubblePos.AnchorRight;
        textHolder.AnchorBottom = bubblePos.AnchorBottom;
        textHolder.AnchorTop = bubblePos.AnchorTop;
        textHolder.GrowHorizontal = bubblePos.GrowHorizontal;
        textHolder.GrowVertical = bubblePos.GrowVertical;
        msgLabel.HorizontalAlignment = bubblePos.LabelHorizontalAlignment;
        buttonContainer.Alignment = bubblePos.ButtonsHorizontalAlignment;

        Vector2 imgOutmostPxPos = getOutmostPixelPosition();
        if (imgOutmostPxPos.X > -1)
        {
            switch (bubblePos.GrowHorizontal)
            {
                case GrowDirection.Begin:
                    int marginRight = (int)textHolder.Position.X + (int)textHolder.Size.X - (int)getOutmostPixelPosition().X;
                    textMarginContainer.AddThemeConstantOverride("margin_right", marginRight);
                    break;
                case GrowDirection.End:
                    int marginLeft = (int)getOutmostPixelPosition().X - (int)textHolder.Position.X;
                    textMarginContainer.AddThemeConstantOverride("margin_left", marginLeft);
                    break;
                default:
                    // unhandled GrowDirection.Both
                    break;
            }
        }

        Visible = false;
        Modulate = Color.Color8(255, 255, 255, 0);
    }

    public void AddOption(string text, Callable callback, string tooltip = null)
    {
        Button button = buttonTemplate.Duplicate() as Button;

        button.Text = text;
        button.TooltipText = tooltip;
        button.Visible = true;
        button.Pressed += () =>
        {
            callback.Call();
        };

        buttonContainer.AddChild(button);
        Options[text] = button;
    }

    public void AddFlatOption(string text, Callable callback, string tooltip = null)
    {
        Button button = flatButtonTemplate.Duplicate() as Button;

        button.Text = text;
        button.TooltipText = tooltip;
        button.Visible = true;
        button.Pressed += () =>
        {
            callback.Call();
        };

        buttonContainer.AddChild(button);
        Options[text] = button;
    }

    public async Task Show(bool show = true)
    {
        Shown = show;

        MoveToFront();

        if (!IsNodeReady())
        {
            await ToSignal(this, Node.SignalName.Ready);
        }

        if (show)
        {
            Visible = Shown;
        }

        Tween tween = CreateTween().SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(this, "modulate", Color.Color8(255, 255, 255, (byte)(show ? 255 : 0)), 0.1);
        tween.TweenCallback(
            Callable.From(() =>
            {
                Visible = Shown;

                if (msgLabel.VisibleRatio == 0)
                {
                    playTypingEffect(1f);
                }
                else if (msgLabel.VisibleRatio < msgLabel.GetTotalCharacterCount())
                {
                    msgLabel.VisibleRatio = 1;
                }
            })
        );
    }

    public new void Hide()
    {
        _ = Show(false);
    }

    public void UpdateMsg(string msg)
    {
        msgLabel.VisibleRatio = 0;

        Message = msg;
        msgLabel.Text = msg;

        playTypingEffect(1.5f);
    }

    public void UpdateImg(int catNumber)
    {
        catPath = ResourceLoader.Exists($"res://textures/ui/cat{catNumber}.png")
            ? $"res://textures/ui/cat{catNumber}.png"
            : "res://textures/ui/cat0.png";
        catTexture = GD.Load<Texture2D>(catPath);
    }

    public void GoToNextMessagePage(bool hideIfLast = false)
    {
        if (CurrentPage + 1 > MessagePages.Count - 1)
        {
            if (hideIfLast)
            {
                Hide();
            }
            return;
        }

        CurrentPage++;
        UpdateMsg(MessagePages[CurrentPage]);
    }

    public void GoToPage(int page)
    {
        if (page > MessagePages.Count - 1)
        {
            return;
        }

        CurrentPage = page;
        UpdateMsg(MessagePages[CurrentPage]);
    }

    private Vector2 getOutmostPixelPosition()
    {
        float imgScale = Math.Min(Size.X / catTexture.GetWidth(), Size.Y / catTexture.GetHeight());
        float widthOffset = (Size.X - catTexture.GetWidth() * imgScale) / 2;
        float heightOffset = (Size.Y - catTexture.GetHeight() * imgScale) / 2;
        Rect2 textureImgRect = new(widthOffset, heightOffset, catTexture.GetSize() * imgScale);
        Rect2 overlapRect = textHolder.GetRect().Intersection(textureImgRect);

        if (overlapRect.HasArea())
        {
            // scan the part of the image that overlaps with the container (and the part over/under it) for the leftmost/rightmost pixel
            Vector2I firstPxToScan;
            Vector2I lastPxToScan;

            switch (bubblePos.GrowVertical)
            {
                case GrowDirection.Begin:
                    firstPxToScan = new((int)Math.Floor((overlapRect.Position.X - widthOffset) / imgScale), 0);
                    lastPxToScan = new(
                        (int)Math.Ceiling((overlapRect.End.X - widthOffset) / imgScale),
                        (int)Math.Ceiling((overlapRect.End.Y - heightOffset) / imgScale)
                    );
                    break;
                case GrowDirection.Both:
                    firstPxToScan = new((int)Math.Floor((overlapRect.Position.X - widthOffset) / imgScale), 0);
                    lastPxToScan = new((int)Math.Ceiling((overlapRect.End.X - widthOffset) / imgScale), catTexture.GetHeight());
                    break;
                default:
                    firstPxToScan = new(
                        (int)Math.Floor((overlapRect.Position.X - widthOffset) / imgScale),
                        (int)Math.Floor((overlapRect.Position.Y - heightOffset) / imgScale)
                    );
                    lastPxToScan = new((int)Math.Ceiling((overlapRect.End.X - widthOffset) / imgScale), catTexture.GetHeight());
                    break;
            }

            firstPxToScan = firstPxToScan.Max(Vector2I.Zero);
            lastPxToScan = lastPxToScan.Min((Vector2I)catTexture.GetSize());

            Image catImg = catTexture.GetImage();
            if (catImg.IsCompressed())
            {
                catImg.Decompress();
            }

            Vector2I currentPx = firstPxToScan;
            int? outmostX = null;
            int? outmostY = null;

            while (currentPx.X < lastPxToScan.X && currentPx.Y < lastPxToScan.Y)
            {
                if (catImg.GetPixelv(currentPx).A > 0f)
                {
                    switch (bubblePos.GrowHorizontal)
                    {
                        case GrowDirection.Begin:
                            if (outmostX == null || currentPx.X < outmostX)
                            {
                                outmostX = currentPx.X;
                                outmostY = currentPx.Y;
                            }
                            break;
                        case GrowDirection.End:
                            if (outmostX == null || currentPx.X > outmostX)
                            {
                                outmostX = currentPx.X;
                                outmostY = currentPx.Y;
                            }
                            break;
                        default:
                            // unhandled GrowDirection.Both
                            break;
                    }
                }

                currentPx.X++;
                if (currentPx.X >= lastPxToScan.X)
                {
                    currentPx.Y++;
                    currentPx.X = firstPxToScan.X;
                }
            }

            if (outmostX == null || outmostY == null)
            {
                return new(-1, -1);
            }

            Vector2 outmostPxPos = new(widthOffset + (int)outmostX * imgScale, heightOffset + (int)outmostY * imgScale);
            return outmostPxPos;
        }
        else
        {
            return new(-1, -1); // (-1, -1) to indicate it doesn't overlap
        }
    }

    private void playTypingEffect(float time)
    {
        typingAnim?.Kill();

        msgLabel.VisibleRatio = 0;

        // typingAnim = CreateTween().SetTrans(Tween.TransitionType.Sine);
        typingAnim = CreateTween();
        typingAnim.TweenProperty(msgLabel, "visible_ratio", 1, time);
        typingAnim.Play();
    }

    private void skipTypingAnimation(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseButton && mouseButton.Pressed)
        {
            typingAnim?.Kill();
            msgLabel.VisibleRatio = 1;
        }
    }
}
