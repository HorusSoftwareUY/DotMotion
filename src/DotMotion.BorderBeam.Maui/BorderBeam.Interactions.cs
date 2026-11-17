using System.Windows.Input;

namespace DotMotion;

public sealed partial class BorderBeam
{
    const string PressAnimation = "DotMotion.Press";
    Button? _interactionButton;
    View? _interactionInput;
    NativeInputAppearance? _inputAppearance;
    View? _feedbackTarget;
    ICommand? _observedCommand;
    double _restScale = 1, _restOpacity = 1;
    bool _pressOwnsScale;
    readonly CardPressSession _cardSession = new();
    View? _interactionContent;

    /// <summary>Optional preset. None leaves all interaction styling to the application.</summary>
    public static readonly BindableProperty InteractionProperty = BindableProperty.Create(nameof(Interaction),
        typeof(BorderBeamInteraction), typeof(BorderBeam), BorderBeamInteraction.None,
        validateValue: (_, v) => Enum.IsDefined((BorderBeamInteraction)v),
        propertyChanged: (v, _, _) => ((BorderBeam)v).WireInteraction());
    /// <summary>Opt-in removal of the first supported input's native frame/background.</summary>
    public static readonly BindableProperty RemoveNativeBorderProperty = BindableProperty.Create(nameof(RemoveNativeBorder), typeof(bool), typeof(BorderBeam), false,
        propertyChanged: (v, _, _) => ((BorderBeam)v).WireInteraction());
    /// <summary>Opt-in uniform minimum horizontal text inset in dp; -1 preserves native padding.</summary>
    public static readonly BindableProperty InputHorizontalPaddingProperty = BindableProperty.Create(nameof(InputHorizontalPadding), typeof(double), typeof(BorderBeam), -1d,
        validateValue: (_, value) => value is double d && double.IsFinite(d) && (d == -1 || d >= 0 && d <= 256),
        propertyChanged: (v, _, _) => ((BorderBeam)v).WireInteraction());
    /// <summary>Minimum input focus outline width in dp.</summary>
    public static readonly BindableProperty FocusLineWidthProperty = Number(nameof(FocusLineWidth), 1.5, 0, 24);
    /// <summary>Explicit, reversible native input frame removal; default false.</summary>
    public bool RemoveNativeBorder { get => (bool)GetValue(RemoveNativeBorderProperty); set => SetValue(RemoveNativeBorderProperty, value); }
    /// <summary>Uniform minimum horizontal text inset in dp for the first input; -1 preserves native padding.</summary>
    public double InputHorizontalPadding { get => (double)GetValue(InputHorizontalPaddingProperty); set => SetValue(InputHorizontalPaddingProperty, value); }
    /// <summary>Minimum full-outline width while the Input preset is editing/open.</summary>
    public double FocusLineWidth { get => (double)GetValue(FocusLineWidthProperty); set => SetValue(FocusLineWidthProperty, value); }
    /// <summary>Action for an interactive card. Button commands remain on the native Button.</summary>
    public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(BorderBeam),
        propertyChanged: (v, _, _) => ((BorderBeam)v).WireInteraction());
    /// <summary>Parameter supplied to the card command.</summary>
    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(BorderBeam),
        propertyChanged: (v, _, _) => ((BorderBeam)v).ResetPress());
    static readonly BindablePropertyKey IsPressedPropertyKey = BindableProperty.CreateReadOnly(nameof(IsPressed), typeof(bool), typeof(BorderBeam), false);
    /// <summary>True while the optional press preset is active.</summary>
    public static readonly BindableProperty IsPressedProperty = IsPressedPropertyKey.BindableProperty;
    static readonly BindablePropertyKey IsInputFocusedPropertyKey = BindableProperty.CreateReadOnly(nameof(IsInputFocused), typeof(bool), typeof(BorderBeam), false);
    /// <summary>True while the first supported input is editing or its native selector is open.</summary>
    public static readonly BindableProperty IsInputFocusedProperty = IsInputFocusedPropertyKey.BindableProperty;

    /// <summary>Optional behavior included in the package. Default: None.</summary>
    public BorderBeamInteraction Interaction { get => (BorderBeamInteraction)GetValue(InteractionProperty); set => SetValue(InteractionProperty, value); }
    /// <summary>Action for the Card preset; informational cards need no command or preset.</summary>
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    /// <summary>Parameter for the Card preset's command.</summary>
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }
    /// <summary>Whether the native button or interactive card is being pressed.</summary>
    public bool IsPressed => (bool)GetValue(IsPressedProperty);
    /// <summary>Whether the observed input is editing/open, independent of persistent selection.</summary>
    public bool IsInputFocused => (bool)GetValue(IsInputFocusedProperty);

    void WireInteraction()
    {
        UnwireInteraction();
        if (!_attached || Content is null) return;
        _interactionContent = Content;
        _interactionContent.DescendantAdded += InteractionTreeChanged;
        _interactionContent.DescendantRemoved += InteractionTreeChanged;
        if (Interaction == BorderBeamInteraction.Input || RemoveNativeBorder || InputHorizontalPadding >= 0)
        {
            _interactionInput = Descendants(Content).FirstOrDefault(InputFeedback.Supports);
            if (_interactionInput is not null)
            {
                _interactionInput.Focused += InputFocusChanged;
                _interactionInput.Unfocused += InputFocusChanged;
                _interactionInput.PropertyChanged += InputPropertyChanged;
                _interactionInput.HandlerChanging += InputHandlerChanging;
                _interactionInput.HandlerChanged += InputHandlerChanged;
                _interactionInput.Loaded += InputHandlerChanged;
                _inputAppearance = new NativeInputAppearance(_interactionInput);
                UpdateInputAppearance();
            }
        }
        if (Interaction == BorderBeamInteraction.Button)
        {
            _interactionButton = Descendants(Content).OfType<Button>().FirstOrDefault();
            if (_interactionButton is not null)
            {
                _interactionButton.Pressed += NativeButtonPressed;
                _interactionButton.Released += NativeButtonReleased;
                _interactionButton.PropertyChanged += ButtonPropertyChanged;
                _interactionButton.HandlerChanging += InteractionHandlerChanging;
            }
        }
        else if (Interaction == BorderBeamInteraction.Card && Command is not null)
        {
            _observedCommand = Command;
            _observedCommand.CanExecuteChanged += CardCanExecuteChanged;
            ConnectCardTouch();
        }
        UpdateInputFocus();
    }

    void UnwireInteraction()
    {
        ResetPress();
        DisconnectCardTouch();
        if (_interactionContent is not null)
        {
            _interactionContent.DescendantAdded -= InteractionTreeChanged;
            _interactionContent.DescendantRemoved -= InteractionTreeChanged;
            _interactionContent = null;
        }
        if (_interactionButton is not null)
        {
            _interactionButton.Pressed -= NativeButtonPressed;
            _interactionButton.Released -= NativeButtonReleased;
            _interactionButton.PropertyChanged -= ButtonPropertyChanged;
            _interactionButton.HandlerChanging -= InteractionHandlerChanging;
            _interactionButton = null;
        }
        if (_interactionInput is not null)
        {
            _interactionInput.Focused -= InputFocusChanged;
            _interactionInput.Unfocused -= InputFocusChanged;
            _interactionInput.PropertyChanged -= InputPropertyChanged;
            _interactionInput.HandlerChanging -= InputHandlerChanging;
            _interactionInput.HandlerChanged -= InputHandlerChanged;
            _interactionInput.Loaded -= InputHandlerChanged;
            _interactionInput = null;
        }
        _inputAppearance?.Restore(); _inputAppearance = null;
        if (_observedCommand is not null) _observedCommand.CanExecuteChanged -= CardCanExecuteChanged;
        _observedCommand = null;
        if (IsInputFocused) { SetValue(IsInputFocusedPropertyKey, false); Configure(); }
    }

    static IEnumerable<View> Descendants(View view)
    {
        // A nested BorderBeam owns its own interaction preset.
        if (view is BorderBeam) yield break;
        yield return view;
        IEnumerable<View> children = view switch
        {
            Border border when border.Content is not null => [border.Content],
            ContentView content when content.Content is not null => [content.Content],
            ScrollView scroll when scroll.Content is not null => [scroll.Content],
            Layout layout => layout.Children.OfType<View>(),
            _ => [],
        };
        foreach (var child in children)
            foreach (var descendant in Descendants(child)) yield return descendant;
    }

    void NativeButtonPressed(object? sender, EventArgs e)
    {
        if (_attached && _foreground && _pageVisible && IsVisible && _interactionButton is { IsEnabled: true, IsVisible: true } button) BeginPress(button);
    }
    void NativeButtonReleased(object? sender, EventArgs e) => EndPress();
    void ButtonPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IsEnabled) or nameof(IsVisible) or nameof(Button.Command) or nameof(Button.CommandParameter)) ResetPress();
    }
    void InteractionHandlerChanging(object? sender, HandlerChangingEventArgs e) => ResetPress();
    void InteractionTreeChanged(object? sender, ElementEventArgs e) => WireInteraction();
    void InputFocusChanged(object? sender, FocusEventArgs e) => UpdateInputFocus();
    void InputPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IsEnabled) or nameof(IsVisible) or "IsFocused" or "IsOpen") UpdateInputFocus();
    }
    void InputHandlerChanging(object? s, HandlerChangingEventArgs e) => _inputAppearance?.Restore();
    void InputHandlerChanged(object? s, EventArgs e) { UpdateInputAppearance(); UpdateInputFocus(); }
    void UpdateInputAppearance() => _inputAppearance?.Apply(RemoveNativeBorder, InputHorizontalPadding);
    void UpdateInputFocus()
    {
        bool focused = IsEnabled && Interaction == BorderBeamInteraction.Input && InputFeedback.IsEditing(_interactionInput);
        if (focused == IsInputFocused) return;
        SetValue(IsInputFocusedPropertyKey, focused);
        Configure();
    }
    bool CanPressCard => _attached && _foreground && _pageVisible && IsVisible && IsEnabled && Interaction == BorderBeamInteraction.Card && Content is { IsEnabled: true, IsVisible: true } && Command?.CanExecute(CommandParameter) == true;
    void ExecuteCard()
    {
        // Consume before executing: commands can replace content or re-enter the control.
        if (_cardSession.TryActivate()) ExecuteCardAction();
    }
    void ExecuteCardAction() { if (CanPressCard) Command!.Execute(CommandParameter); }
    void CardCanExecuteChanged(object? sender, EventArgs e)
    {
        // A false -> true transition during the same gesture must not re-arm it.
        _cardSession.Cancel();
        if (Dispatcher.IsDispatchRequired) Dispatcher.Dispatch(ResetPress);
        else ResetPress();
    }
    void BeginCardPress(double x, double y)
    {
        _cardSession.Begin(x, y, CanPressCard);
        if (_cardSession.IsPressing && Content is not null) BeginPress(Content);
    }
    void MoveCardPress(double x, double y, double width, double height, double slop)
    {
        _cardSession.Move(x, y, width, height, slop);
        if (!_cardSession.IsPressing) EndPress();
    }
    void ReleaseCardPress(double x, double y, double width, double height, double slop)
    {
        _cardSession.Release(x, y, width, height, slop);
        EndPress();
    }

    void BeginPress(View target)
    {
        if (IsPressed || !IsEnabled) return;
        // Preserve the original scale if the user presses again during the return animation.
        if (!_pressOwnsScale) _restScale = Scale;
        _pressOwnsScale = true; _feedbackTarget = target; _restOpacity = target.Opacity;
        SetValue(IsPressedPropertyKey, true);
        target.Opacity = _restOpacity * .78;
        AnimatePress(_restScale * .97, 90);
    }
    void EndPress()
    {
        if (!IsPressed) return;
        SetValue(IsPressedPropertyKey, false);
        if (_feedbackTarget is not null) _feedbackTarget.Opacity = _restOpacity;
        _feedbackTarget = null;
        AnimatePress(_restScale, 140);
    }
    void AnimatePress(double target, uint duration)
    {
        this.AbortAnimation(PressAnimation);
        if (ReducedMotion) { Scale = _restScale; if (target == _restScale) _pressOwnsScale = false; return; }
        new Animation(v => Scale = v, Scale, target, Easing.CubicOut).Commit(this, PressAnimation, 16, duration, finished: (_, canceled) => { if (!canceled && target == _restScale) _pressOwnsScale = false; });
    }
    void ResetPress()
    {
        _cardSession.Cancel();
        this.AbortAnimation(PressAnimation);
        if (IsPressed) SetValue(IsPressedPropertyKey, false);
        if (_feedbackTarget is not null) { _feedbackTarget.Opacity = _restOpacity; _feedbackTarget = null; }
        if (_pressOwnsScale) { Scale = _restScale; _pressOwnsScale = false; }
    }

    partial void ConnectCardTouch();
    partial void DisconnectCardTouch();
}
