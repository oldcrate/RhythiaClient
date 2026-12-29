using Godot;
using Octokit;

public readonly record struct SpeechBubblePosition(
    float AnchorLeft,
    float AnchorRight,
    float AnchorTop,
    float AnchorBottom,
    Control.GrowDirection GrowHorizontal,
    Control.GrowDirection GrowVertical,
    HorizontalAlignment LabelHorizontalAlignment,
    BoxContainer.AlignmentMode ButtonsHorizontalAlignment
)
{
    // positions derived from cat1
    public static SpeechBubblePosition Left =>
        new(
            AnchorLeft: 0.4f,
            AnchorRight: 0.4f,
            AnchorBottom: 0.3f,
            AnchorTop: 0.3f,
            GrowHorizontal: Control.GrowDirection.Begin,
            GrowVertical: Control.GrowDirection.Begin,
            LabelHorizontalAlignment: HorizontalAlignment.Left,
            ButtonsHorizontalAlignment: BoxContainer.AlignmentMode.End
        );

    public static SpeechBubblePosition Right =>
        new(
            AnchorLeft: 0.7f,
            AnchorRight: 0.7f,
            AnchorBottom: 0.3f,
            AnchorTop: 0.3f,
            GrowHorizontal: Control.GrowDirection.End,
            GrowVertical: Control.GrowDirection.Begin,
            LabelHorizontalAlignment: HorizontalAlignment.Left,
            ButtonsHorizontalAlignment: BoxContainer.AlignmentMode.End
        );
}
