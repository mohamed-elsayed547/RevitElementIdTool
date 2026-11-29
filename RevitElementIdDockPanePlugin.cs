using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Autodesk.Navisworks.Api;

namespace RevitElementIdTool
{
    public sealed class ExtractedElementInfo
    {
        public ModelItem SourceItem { get; }
        public string ElementId { get; }
        public string DisplayName { get; }
        public string CategoryName { get; }

        public ExtractedElementInfo(
            ModelItem sourceItem,
            string elementId,
            string displayName,
            string categoryName)
        {
            SourceItem = sourceItem;
            ElementId = elementId;
            DisplayName = displayName;
            CategoryName = categoryName;
        }
    }

    public sealed class ElementSearchResult
    {
        public ModelItemCollection Matches { get; }
        public List<string> RequestedIds { get; }
        public List<string> FoundIds { get; }
        public List<string> MissingIds { get; }

        public ElementSearchResult(
            ModelItemCollection matches,
            List<string> requestedIds,
            List<string> foundIds,
            List<string> missingIds)
        {
            Matches = matches;
            RequestedIds = requestedIds;
            FoundIds = foundIds;
            MissingIds = missingIds;
        }
    }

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

                string category = GetRevitCategoryOrFirstTab(sourceNode ?? item);

                results.Add(new ExtractedElementInfo(
                    sourceItem: item,
                    elementId: elementId ?? string.Empty,
                    displayName: displayName,
                    categoryName: category));
            }

            return results;
        }

        private static string GetRevitCategoryOrFirstTab(ModelItem node)
        {
            if (node == null || node.IsDisposed) return "Model Item";

            PropertyCategory? itemTab = node.PropertyCategories?
                .FirstOrDefault(c => string.Equals(c.DisplayName, "Item", StringComparison.OrdinalIgnoreCase)
                                  || string.Equals(c.Name, "LcOaNode", StringComparison.OrdinalIgnoreCase));

            if (itemTab != null)
            {
                DataProperty? typeProp = itemTab.Properties?
                    .FirstOrDefault(p => string.Equals(p.DisplayName, "Type", StringComparison.OrdinalIgnoreCase)
                                      || string.Equals(p.DisplayName, "Layer", StringComparison.OrdinalIgnoreCase));

                string? typeVal = typeProp?.Value != null ? FormatVariantValue(typeProp.Value) : null;
                if (!string.IsNullOrWhiteSpace(typeVal))
                {
                    return typeVal!;
                }
            }

            return node.PropertyCategories?
                .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c.DisplayName) && !IsElementIdCategory(c))?
                .DisplayName ?? "Model Item";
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
            if (variant == null) return null;

            VariantDataType dataType = variant.DataType;

            if (dataType == VariantDataType.Int32)
                return variant.ToInt32().ToString(CultureInfo.InvariantCulture);

            if (dataType == VariantDataType.Int64)
                return variant.ToInt64().ToString(CultureInfo.InvariantCulture);

            if (dataType == VariantDataType.Double)
                return Convert.ToInt64(variant.ToDouble(), CultureInfo.InvariantCulture)
                    .ToString(CultureInfo.InvariantCulture);

            if (dataType == VariantDataType.DisplayString)
                return variant.ToDisplayString()?.Trim();

            return variant.ToString()?.Trim();
        }

        public static ElementSearchResult FindByElementIds(Document doc, string rawInput)
        {
            List<string> parsedIds = ParseCommaSeparatedIds(rawInput);
            var matchedCollection = new ModelItemCollection();

            if (doc == null || doc.ActiveSheet == null || parsedIds.Count == 0)
            {
                return new ElementSearchResult(matchedCollection, parsedIds, new List<string>(), parsedIds);
            }

            var seenItems = new HashSet<ModelItem>();
            var foundIdSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string idText in parsedIds)
            {
                List<SearchCondition> candidateConditions = BuildConditionsForSingleId(idText);

                foreach (SearchCondition condition in candidateConditions)
                {
                    Search search = new Search();
                    search.Selection.SelectAll();
                    search.Locations = SearchLocations.DescendantsAndSelf;
                    search.SearchConditions.Add(condition);

                    ModelItemCollection? hits = search.FindAll(doc, false);
                    if (hits == null || hits.Count == 0) continue;

                    foreach (ModelItem hit in hits)
                    {
                        if (hit == null || hit.IsDisposed || !seenItems.Add(hit)) continue;

                        matchedCollection.Add(hit);
                        var (extractedId, _) = FindElementIdInHierarchy(hit);
                        if (!string.IsNullOrWhiteSpace(extractedId))
                        {
                            foundIdSet.Add(extractedId!);
                        }
                        else
                        {
                            foundIdSet.Add(idText);
                        }
                    }

                    // If we already matched this ID via a primary condition, we don't need redundant type scans
                    if (foundIdSet.Contains(idText))
                        break;
                }
            }

            List<string> foundIds = parsedIds.Where(id => foundIdSet.Contains(id)).ToList();
            List<string> missingIds = parsedIds.Where(id => !foundIdSet.Contains(id)).ToList();

            return new ElementSearchResult(matchedCollection, parsedIds, foundIds, missingIds);
        }

        private static List<SearchCondition> BuildConditionsForSingleId(string idText)
        {
            var conditions = new List<SearchCondition>();

            if (long.TryParse(idText, NumberStyles.Integer, CultureInfo.InvariantCulture, out long longVal))
            {
                conditions.Add(
                    SearchCondition.HasPropertyByDisplayName("Element ID", "Value")
                        .EqualValue(VariantData.FromInt64(longVal)));

                conditions.Add(
                    SearchCondition.HasPropertyByName("LcRevitElementId", "LcOaNat64AttributeValue")
                        .EqualValue(VariantData.FromInt64(longVal)));

                if (longVal is >= int.MinValue and <= int.MaxValue)
                {
                    int intVal = (int)longVal;
                    conditions.Add(
                        SearchCondition.HasPropertyByDisplayName("Element ID", "Value")
                            .EqualValue(VariantData.FromInt32(intVal)));
                }
            }

            conditions.Add(
                SearchCondition.HasPropertyByDisplayName("Element ID", "Value")
                    .EqualValue(VariantData.FromDisplayString(idText)));

            conditions.Add(
                SearchCondition.HasPropertyByName("LcRevitElementId", "LcOaNat64AttributeValue")
                    .EqualValue(VariantData.FromDisplayString(idText)));

            return conditions;
        }

        public static List<string> ParseCommaSeparatedIds(string? rawInput)
        {
            if (string.IsNullOrWhiteSpace(rawInput))
                return new List<string>();

            return rawInput
                .Split(new[] { ',', ';', '\n', '\r', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries)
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
