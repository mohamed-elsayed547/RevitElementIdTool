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
        private bool _isSubscribed;

        public RevitElementIdPaneView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            UpdateSelectionSubscription();
            RefreshFromCurrentSelection();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            UnsubscribeSelectionChanged();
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
            if (_isSubscribed) return;
            Document? doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null) return;

            doc.CurrentSelection.Changed += OnCurrentSelectionChanged;
            _isSubscribed = true;
        }

        private void UnsubscribeSelectionChanged()
        {
            if (!_isSubscribed) return;
            Document? doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc != null)
            {
                doc.CurrentSelection.Changed -= OnCurrentSelectionChanged;
            }
            _isSubscribed = false;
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
                    $"Name: {first.DisplayName}\nCategory: {first.CategoryName}\n{idStatus}";
            }
            else
            {
                ElementSummaryTextBlock.Text =
                    $"Selected items: {extracted.Count} | Extracted IDs: {ids.Count}";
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

            ModelItemCollection matches = RevitElementIdService.FindByElementIds(doc, query, out List<string> parsedIds);

            if (matches.Count > 0)
            {
                doc.CurrentSelection.CopyFrom(matches);
                doc.ActiveView?.FocusOnCurrentSelection();

                ExtractedIdTextBox.Text = string.Join(", ", parsedIds);

                SearchStatusTextBlock.Foreground = System.Windows.Media.Brushes.SeaGreen;
                SearchStatusTextBlock.Text = matches.Count == 1
                    ? "Found 1 element — selected and zoomed."
                    : $"Found {matches.Count} elements — selected and zoomed.";
            }
            else
            {
                SearchStatusTextBlock.Foreground = System.Windows.Media.Brushes.Crimson;
                SearchStatusTextBlock.Text = $"Element ID not found ({string.Join(", ", parsedIds)}).";
            }
        }
    }
}
