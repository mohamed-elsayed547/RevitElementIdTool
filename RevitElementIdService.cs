using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Autodesk.Navisworks.Api;

namespace RevitElementIdTool
{
    public sealed record ExtractedElementInfo(
        ModelItem SourceItem,
        string ElementId,
        string DisplayName,
        string CategoryName);

    public static class RevitElementIdService
    {
        private static readonly HashSet<string> ElementIdCategoryNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Element ID",
            "LcRevitElementId",
            "Autodesk_Revit_Element_Id"
        };

        private static readonly HashSet<string> ElementIdPropertyNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Value",
            "LcOaNat64AttributeValue"
        };

        public static List<ExtractedElementInfo> ExtractFromItems(IEnumerable<ModelItem> items)
        {
            var results = new List<ExtractedElementInfo>();
            if (items == null) return results;

            foreach (ModelItem item in items)
            {
                if (item == null || item.IsDisposed) continue;

                var (elementId, sourceNode) = FindElementIdInHierarchy(item);
                string displayName = !string.IsNullOrWhiteSpace(item.DisplayName)
                    ? item.DisplayName
                    : sourceNode?.DisplayName ?? "(Unnamed Item)";

                string category = sourceNode?.PropertyCategories?
                    .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c.DisplayName))?
                    .DisplayName ?? "Model Item";

                results.Add(new ExtractedElementInfo(
                    SourceItem: item,
                    ElementId: elementId ?? string.Empty,
                    DisplayName: displayName,
                    CategoryName: category));
            }

            return results;
        }

        private static (string? ElementId, ModelItem? SourceNode) FindElementIdInHierarchy(ModelItem startItem)
        {
            foreach (ModelItem current in startItem.AncestorsAndSelf)
            {
                if (current == null || current.IsDisposed) continue;

                foreach (PropertyCategory category in current.PropertyCategories)
                {
                    if (!IsElementIdCategory(category)) continue;

                    DataProperty? valueProp = category.Properties.FirstOrDefault(IsElementIdProperty)
                                         ?? category.Properties.FirstOrDefault();

                    if (valueProp?.Value != null)
                    {
                        string? formatted = FormatVariantValue(valueProp.Value);
                        if (!string.IsNullOrWhiteSpace(formatted))
                        {
                            return (formatted, current);
                        }
                    }
                }
            }

            return (null, null);
        }

        private static bool IsElementIdCategory(PropertyCategory category)
        {
            return ElementIdCategoryNames.Contains(category.DisplayName)
                || ElementIdCategoryNames.Contains(category.Name)
                || ElementIdCategoryNames.Contains(category.CombinedName);
        }

        private static bool IsElementIdProperty(DataProperty prop)
        {
            return ElementIdPropertyNames.Contains(prop.DisplayName)
                || ElementIdPropertyNames.Contains(prop.Name)
                || ElementIdPropertyNames.Contains(prop.CombinedName);
        }

        private static string? FormatVariantValue(VariantData variant)
        {
            return variant.DataType switch
            {
                VariantDataType.Int32 => variant.ToInt32().ToString(CultureInfo.InvariantCulture),
                VariantDataType.Int64 => variant.ToInt64().ToString(CultureInfo.InvariantCulture),
                VariantDataType.Double => Convert.ToInt64(variant.ToDouble(), CultureInfo.InvariantCulture)
                    .ToString(CultureInfo.InvariantCulture),
                VariantDataType.DisplayString => variant.ToDisplayString()?.Trim(),
                _ => variant.ToString()?.Trim()
            };
        }

        public static ModelItemCollection FindByElementIds(Document doc, string rawInput, out List<string> parsedIds)
        {
            parsedIds = ParseCommaSeparatedIds(rawInput);
            var matchedCollection = new ModelItemCollection();

            if (doc == null || doc.ActiveSheet == null || parsedIds.Count == 0)
            {
                return matchedCollection;
            }

            var seenItems = new HashSet<ModelItem>();

            foreach (string rawId in parsedIds)
            {
                Search search = BuildElementIdSearch(rawId);
                ModelItemCollection? hits = search.FindAll(doc, false);

                if (hits == null) continue;

                foreach (ModelItem hit in hits)
                {
                    if (hit != null && !hit.IsDisposed && seenItems.Add(hit))
                    {
                        matchedCollection.Add(hit);
                    }
                }
            }

            return matchedCollection;
        }

        private static Search BuildElementIdSearch(string idText)
        {
            var search = new Search();
            search.Selection.SelectAll();
            search.Locations = SearchLocations.DescendantsAndSelf;

            var idConditions = new List<SearchCondition>
            {
                SearchCondition.HasPropertyByDisplayName("Element ID", "Value")
                    .EqualValue(VariantData.FromDisplayString(idText)),

                SearchCondition.HasPropertyByName("LcRevitElementId", "LcOaNat64AttributeValue")
                    .EqualValue(VariantData.FromDisplayString(idText))
            };

            if (long.TryParse(idText, NumberStyles.Integer, CultureInfo.InvariantCulture, out long longVal))
            {
                idConditions.Add(
                    SearchCondition.HasPropertyByDisplayName("Element ID", "Value")
                        .EqualValue(VariantData.FromInt64(longVal)));

                idConditions.Add(
                    SearchCondition.HasPropertyByName("LcRevitElementId", "LcOaNat64AttributeValue")
                        .EqualValue(VariantData.FromInt64(longVal)));

                if (longVal is >= int.MinValue and <= int.MaxValue)
                {
                    int intVal = (int)longVal;
                    idConditions.Add(
                        SearchCondition.HasPropertyByDisplayName("Element ID", "Value")
                            .EqualValue(VariantData.FromInt32(intVal)));
                }
            }

            SearchCondition combined = idConditions[0];
            for (int i = 1; i < idConditions.Count; i++)
            {
                combined = combined.Or(idConditions[i]);
            }

            search.SearchConditions.Add(combined);
            return search;
        }

        public static List<string> ParseCommaSeparatedIds(string? rawInput)
        {
            if (string.IsNullOrWhiteSpace(rawInput))
                return new List<string>();

            return rawInput
                .Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static bool TryCopyToClipboard(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;

            try
            {
                if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
                {
                    System.Windows.Clipboard.SetText(text);
                    return true;
                }

                Exception? threadEx = null;
                var staThread = new Thread(() =>
                {
                    try
                    {
                        System.Windows.Clipboard.SetText(text);
                    }
                    catch (Exception ex)
                    {
                        threadEx = ex;
                    }
                });

                staThread.SetApartmentState(ApartmentState.STA);
                staThread.Start();
                staThread.Join(TimeSpan.FromSeconds(3));
                return threadEx == null;
            }
            catch
            {
                return false;
            }
        }
    }
}
