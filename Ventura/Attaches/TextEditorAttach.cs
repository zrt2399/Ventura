using System;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using Synthora.Utils;

namespace Ventura.Attaches
{
    public class TextEditorAttach
    {
        private static readonly ConditionalWeakTable<object, WeakReference<TextEditor>> DocumentToEditorMap = [];

        public static readonly AttachedProperty<bool> UseDefaultOptionsProperty =
            AvaloniaProperty.RegisterAttached<TextEditorAttach, TextEditor, bool>("UseDefaultOptions");

        public static readonly AttachedProperty<bool> AutoAddContextFlyoutProperty =
            AvaloniaProperty.RegisterAttached<TextEditorAttach, TextEditor, bool>("AutoAddContextFlyout");

        public static readonly AttachedProperty<bool> AutoScrollToEndProperty =
            AvaloniaProperty.RegisterAttached<TextEditorAttach, TextEditor, bool>("AutoScrollToEnd");

        static TextEditorAttach()
        {
            AutoAddContextFlyoutProperty.Changed.AddClassHandler<TextEditor, bool>((s, e) => OnAutoAddContextFlyoutChanged(e));
            AutoScrollToEndProperty.Changed.AddClassHandler<TextEditor, bool>((s, e) => OnAutoScrollToEndChanged(e));
            UseDefaultOptionsProperty.Changed.AddClassHandler<TextEditor, bool>((s, e) => OnUseDefaultOptionsChanged(e));
        }

        public static bool GetUseDefaultOptions(TextEditor obj) => obj.GetValue(UseDefaultOptionsProperty);
        public static void SetUseDefaultOptions(TextEditor obj, bool value) => obj.SetValue(UseDefaultOptionsProperty, value);

        public static bool GetAutoAddContextFlyout(TextEditor obj) => obj.GetValue(AutoAddContextFlyoutProperty);
        public static void SetAutoAddContextFlyout(TextEditor obj, bool value) => obj.SetValue(AutoAddContextFlyoutProperty, value);

        public static bool GetAutoScrollToEnd(TextEditor obj) => obj.GetValue(AutoScrollToEndProperty);
        public static void SetAutoScrollToEnd(TextEditor obj, bool value) => obj.SetValue(AutoScrollToEndProperty, value);

        private static void OnUseDefaultOptionsChanged(AvaloniaPropertyChangedEventArgs<bool> e)
        {
            if (e.Sender is not TextEditor textEditor)
            {
                return;
            }

            Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (e.NewValue.Value)
                {
                    textEditor.Options.AllowScrollBelowDocument = false;
                    textEditor.TextArea.SelectionCornerRadius = 0;
                    textEditor.TextArea[!TextArea.SelectionBorderProperty] = new DynamicResourceExtension("TextEditorTextAreaSelectionBorder");
                    textEditor.TextArea[!TextArea.SelectionBrushProperty] = new DynamicResourceExtension("TextEditorTextAreaSelectionBrush");
                    textEditor.TextArea[!TextArea.SelectionForegroundProperty] = new DynamicResourceExtension("TextEditorTextAreaSelectionForeground");
                    textEditor[!TextEditor.SearchResultsBrushProperty] = new DynamicResourceExtension("TextEditorSearchResultsBrush");
                }
                else
                {
                    textEditor.Options.AllowScrollBelowDocument = true;
                    textEditor.TextArea.ClearValue(TextArea.SelectionCornerRadiusProperty);
                    textEditor.TextArea.ClearValue(TextArea.SelectionCornerRadiusProperty);
                    textEditor.TextArea.ClearValue(TextArea.SelectionForegroundProperty);
                    textEditor.TextArea.ClearValue(TextArea.SelectionBrushProperty);
                    textEditor.ClearValue(TextEditor.SearchResultsBrushProperty);
                }
            }, DispatcherPriority.Loaded);
        }

        private static void OnAutoAddContextFlyoutChanged(AvaloniaPropertyChangedEventArgs<bool> e)
        {
            if (e.Sender is TextEditor textEditor)
            {
                Dispatcher.UIThread.InvokeAsync(() =>
                {
                    textEditor.PropertyChanged -= TextEditor_PropertyChanged;

                    if (e.NewValue.Value)
                    {
                        SetContextFlyout(textEditor);
                        textEditor.PropertyChanged += TextEditor_PropertyChanged;
                    }
                    else
                    {
                        textEditor.ClearValue(Control.ContextFlyoutProperty);
                    }
                }, DispatcherPriority.Loaded);
            }
        }

        private static void TextEditor_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == TextEditor.IsReadOnlyProperty && sender is TextEditor textEditor)
            {
                SetContextFlyout(textEditor);
            }
        }

        private static void SetContextFlyout(TextEditor textEditor)
        {
            var menuFlyout = new MenuFlyout();
            if (textEditor.IsReadOnly)
            {
                menuFlyout.Items.Add(GetCopyMenuItem(textEditor));
            }
            else
            {
                var cutMenuItem = new MenuItem();
                cutMenuItem[!HeaderedSelectingItemsControl.HeaderProperty] = new DynamicResourceExtension("StringTextFlyoutCutText");
                cutMenuItem.InputGesture = TextBox.CutGesture;
                cutMenuItem.Click += (sender, e) => textEditor.Cut();
                menuFlyout.Items.Add(cutMenuItem);

                menuFlyout.Items.Add(GetCopyMenuItem(textEditor));

                var pasteMenuItem = new MenuItem();
                pasteMenuItem[!HeaderedSelectingItemsControl.HeaderProperty] = new DynamicResourceExtension("StringTextFlyoutPasteText");
                pasteMenuItem.InputGesture = TextBox.PasteGesture;
                pasteMenuItem.Click += (sender, e) => textEditor.Paste();
                menuFlyout.Items.Add(pasteMenuItem);
            }
            var selectAllItem = new MenuItem();
            selectAllItem[!HeaderedSelectingItemsControl.HeaderProperty] = new DynamicResourceExtension("StringTextFlyoutSelectAllText");
            selectAllItem.InputGesture = GestureUtils.SelectAllGesture;
            selectAllItem.Click += (sender, e) => textEditor.SelectAll();
            menuFlyout.Items.Add(selectAllItem);
            textEditor.SetCurrentValue(Control.ContextFlyoutProperty, menuFlyout);
        }

        private static MenuItem GetCopyMenuItem(TextEditor textEditor)
        {
            var copyMenuItem = new MenuItem();
            copyMenuItem[!MenuItem.IconProperty] = new DynamicResourceExtension("TextCopyIcon");
            copyMenuItem[!HeaderedSelectingItemsControl.HeaderProperty] = new DynamicResourceExtension("StringTextFlyoutCopyText");
            copyMenuItem.InputGesture = TextBox.CopyGesture;
            copyMenuItem.Click += (sender, e) => textEditor.Copy();
            return copyMenuItem;
        }

        private static void CleanUp(TextDocument? textDocument)
        {
            if (textDocument != null)
            {
                textDocument.UpdateFinished -= Document_UpdateFinished;
                DocumentToEditorMap.Remove(textDocument);
            }
        }

        private static void OnAutoScrollToEndChanged(AvaloniaPropertyChangedEventArgs<bool> e)
        {
            if (e.Sender is not TextEditor textEditor)
            {
                return;
            }
            textEditor.DocumentChanged -= TextEditor_DocumentChanged;
            if (e.NewValue.Value)
            {
                textEditor.DocumentChanged += TextEditor_DocumentChanged;
            }

            if (textEditor.Document != null)
            {
                if (e.OldValue.Value)
                {
                    // 解绑事件并移除映射
                    CleanUp(textEditor.Document);
                }

                if (e.NewValue.Value)
                {
                    // 绑定事件并添加映射
                    DocumentToEditorMap.AddOrUpdate(textEditor.Document, new WeakReference<TextEditor>(textEditor));
                    textEditor.Document.UpdateFinished += Document_UpdateFinished;
                }
            }
        }

        private static void TextEditor_DocumentChanged(object? sender, DocumentChangedEventArgs e)
        {
            if (sender is TextEditor textEditor)
            {
                CleanUp(e.OldDocument);

                var args = new AvaloniaPropertyChangedEventArgs<bool>(textEditor, AutoScrollToEndProperty, new Optional<bool>(true), new BindingValue<bool>(GetAutoScrollToEnd(textEditor)), BindingPriority.LocalValue);
                OnAutoScrollToEndChanged(args);

                if (GetAutoScrollToEnd(textEditor))
                {
                    ScrollToEnd(textEditor);
                }
            }
        }

        private static void Document_UpdateFinished(object? sender, EventArgs e)
        {
            if (sender != null && DocumentToEditorMap.TryGetValue(sender, out var textEditor))
            {
                if (textEditor.TryGetTarget(out var actualTextEditor))
                {
                    ScrollToEnd(actualTextEditor);
                }
                else
                {
                    CleanUp(sender as TextDocument);
                }
            }
        }

        private static void ScrollToEnd(TextEditor textEditor)
        {
            Dispatcher.UIThread.InvokeAsync(textEditor.ScrollToEnd, DispatcherPriority.Loaded);
        }
    }
}