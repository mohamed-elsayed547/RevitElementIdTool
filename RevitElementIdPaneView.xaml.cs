using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Autodesk.Navisworks.Api;

namespace RevitElementIdTool
{
    public partial class RevitElementIdPaneView : System.Windows.Controls.UserControl
    {
        private Document? _subscribedDoc;

        public RevitElementIdPaneView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            Autodesk.Navisworks.Api.Application.ActiveDocumentChanged += OnActiveDocumentChanged;
            UpdateSelectionSubscription();
            RefreshFromCurrentSelection();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            Autodesk.Navisworks.Api.Application.ActiveDocumentChanged -= OnActiveDocumentChanged;
            UnsubscribeSelectionChanged();
        }

        private void OnActiveDocumentChanged(object? sender, EventArgs e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                UnsubscribeSelectionChanged();
                UpdateSelectionSubscription();
                RefreshFromCurrentSelection();
            });
        }

        private void LiveSyncCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            UpdateSelectionSubscription();
            if (LiveSyncCheckBox.IsChecked == true)
            {
                RefreshFromCurrentSelection();
            }
        }

        private void UpdateSelectionSubscription()
        {
            if (LiveSyncCheckBox.IsChecked == true)
            {
                SubscribeSelectionChanged();
            }
            else
            {
                UnsubscribeSelectionChanged();
            }
        }

        private void SubscribeSelectionChanged()
        {
            Document? doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null) return;

            if (ReferenceEquals(_subscribedDoc, doc)) return;

            UnsubscribeSelectionChanged();
            doc.CurrentSelection.Changed += OnCurrentSelectionChanged;
            _subscribedDoc = doc;
        }

        private void UnsubscribeSelectionChanged()
        {
            if (_subscribedDoc != null)
            {
                try
                {
                    _subscribedDoc.CurrentSelection.Changed -= OnCurrentSelectionChanged;
                }
                catch
                {
                    // Document may already be disposed on close
                }
                _subscribedDoc = null;
            }
        }

        private void OnCurrentSelectionChanged(object? sender, EventArgs e)
        {
            if (LiveSyncCheckBox.IsChecked != true) return;
            Dispatcher.InvokeAsync(RefreshFromCurrentSelection);
        }

        private void GetIdButton_Click(object sender, RoutedEventArgs e)
        {
            RefreshFromCurrentSelection();
        }

        public void RefreshFromCurrentSelection()
        {
            Document? doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
            {
                ExtractedIdTextBox.Text = string.Empty;
                ElementSummaryTextBlock.Text = "No active document open.";
                return;
            }

            ModelItemCollection selected = doc.CurrentSelection.SelectedItems;
            if (selected == null || selected.Count == 0)
            {
                ExtractedIdTextBox.Text = string.Empty;
                ElementSummaryTextBlock.Text = "No element currently selected.";
                return;
            }

            List<ExtractedElementInfo> extracted = RevitElementIdService.ExtractFromItems(selected);
            List<string> ids = extracted
                .Select(x => x.ElementId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            ExtractedIdTextBox.Text = string.Join(", ", ids);

            if (extracted.Count == 1)
            {
                ExtractedElementInfo first = extracted[0];
                string idStatus = string.IsNullOrWhiteSpace(first.ElementId)
                    ? "Revit Element ID property not found on this item or its ancestors."
                    : $"Element ID: {first.ElementId}";

                ElementSummaryTextBlock.Text =
                    $"Name: {first.DisplayName}\nType / Tab: {first.CategoryName}\n{idStatus}";
            }
            else
            {
                ElementSummaryTextBlock.Text =
                    $"Selected items: {extracted.Count} | Unique IDs: {ids.Count}";
            }
        }

        private async void CopyIdButton_Click(object sender, RoutedEventArgs e)
        {
            string textToCopy = ExtractedIdTextBox.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(textToCopy))
            {
                CopyFeedbackTextBlock.Foreground = System.Windows.Media.Brushes.Crimson;
                CopyFeedbackTextBlock.Text = "Nothing to copy.";
                return;
            }

            bool copied = RevitElementIdService.TryCopyToClipboard(textToCopy);
            if (copied)
            {
                CopyFeedbackTextBlock.Foreground = System.Windows.Media.Brushes.SeaGreen;
                CopyFeedbackTextBlock.Text = $"Copied \"{textToCopy}\" to clipboard.";
            }
            else
            {
                CopyFeedbackTextBlock.Foreground = System.Windows.Media.Brushes.Crimson;
                CopyFeedbackTextBlock.Text = "Clipboard access failed.";
            }

            await Task.Delay(2500);
            CopyFeedbackTextBlock.Text = string.Empty;
        }

        private void SearchIdTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                ExecuteSearchAndZoom();
            }
        }

        private void SearchAndZoomButton_Click(object sender, RoutedEventArgs e)
        {
            ExecuteSearchAndZoom();
        }

        private void ClearSearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchIdTextBox.Text = string.Empty;
            SearchStatusTextBlock.Foreground = System.Windows.Media.Brushes.DimGray;
            SearchStatusTextBlock.Text = "Ready.";
            SearchIdTextBox.Focus();
        }

        private void ExecuteSearchAndZoom()
        {
            Document? doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null || doc.ActiveSheet == null)
            {
                SearchStatusTextBlock.Foreground = System.Windows.Media.Brushes.Crimson;
                SearchStatusTextBlock.Text = "No active model sheet available.";
                return;
            }

            string query = SearchIdTextBox.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(query))
            {
                SearchStatusTextBlock.Foreground = System.Windows.Media.Brushes.Crimson;
                SearchStatusTextBlock.Text = "Enter at least one Element ID.";
                return;
            }

            ElementSearchResult result = RevitElementIdService.FindByElementIds(doc, query);

            if (result.Matches.Count > 0)
            {
                doc.CurrentSelection.CopyFrom(result.Matches);
                doc.ActiveView?.FocusOnCurrentSelection();

                ExtractedIdTextBox.Text = string.Join(", ", result.FoundIds);

                if (result.MissingIds.Count == 0)
                {
                    SearchStatusTextBlock.Foreground = System.Windows.Media.Brushes.SeaGreen;
                    SearchStatusTextBlock.Text = result.Matches.Count == 1
                        ? "Found 1 element — selected and zoomed."
                        : $"Found {result.Matches.Count} elements — selected and zoomed.";
                }
                else
                {
                    SearchStatusTextBlock.Foreground = System.Windows.Media.Brushes.DarkOrange;
                    SearchStatusTextBlock.Text =
                        $"Found {result.Matches.Count} element(s). Missing IDs: {string.Join(", ", result.MissingIds)}";
                }
            }
            else
            {
                SearchStatusTextBlock.Foreground = System.Windows.Media.Brushes.Crimson;
                SearchStatusTextBlock.Text = $"Element ID not found ({string.Join(", ", result.RequestedIds)}).";
            }
        }
    }
}
