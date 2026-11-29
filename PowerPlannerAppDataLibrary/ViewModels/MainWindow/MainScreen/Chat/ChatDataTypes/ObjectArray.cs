using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatDataTypes
{
    internal class ObjectArray : BaseAddOrEditItem
    {
        public override string DataTypeName => "Array";

        public required NestedObject ItemProperties { get; set; }

        public override BaseDataItem CreateDataItem(AddOrEditMode mode)
        {
            throw new NotImplementedException();
        }

        protected override BaseAddOrEditItemProperty[] GetProperties()
        {
            throw new NotImplementedException();
        }
    }

    internal class ObjectArrayProperty : BaseAddOrEditItemProperty
    {
        public required NestedObject ItemProperties { get; set; }

        private NestedObject[] _items;

        private bool _hasSetValue = false;
        public override void SetValue(JsonElement value)
        {
            if (value.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException($"Expected an array for property {Name}, but got {value.ValueKind}.");
            }

            _hasSetValue = true;

            List<NestedObject> items = new List<NestedObject>();

            foreach (var item in value.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    throw new ArgumentException($"Expected an object for each item in the array for property {Name}, but got {item.ValueKind}.");
                }
                NestedObject nestedObject = new NestedObject
                {
                    NestedProperties = ItemProperties.NestedProperties.Select(i => i.Clone()).ToArray()
                };
                nestedObject.SetPropertiesAndValidateHasRequiredProperties(item, AddOrEditMode.Add);
                items.Add(nestedObject);
            }

            _items = items.ToArray();
        }

        /// <summary>
        /// Returns an array of NestedObject items
        /// </summary>
        /// <returns></returns>
        public override object GetValue()
        {
            return _items;
        }

        public override bool HasSetValue => _hasSetValue;

        public override Dictionary<string, JsonNode> GetJsonSchemaTypeProperties()
        {
            var (properties, required) = ItemProperties.GeneratePropertiesAndRequiredSchema(AddOrEditMode.Add);

            var itemsJsonObj = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = properties
            };
            if (required != null)
            {
                itemsJsonObj["required"] = required;
            }

            var answer = new Dictionary<string, JsonNode>
            {
                ["type"] = "array",
                ["items"] = itemsJsonObj
            };

            return answer;
        }

        public override BaseAddOrEditItemProperty Clone()
        {
            throw new NotImplementedException("Power Planner code error: Clone not implemented");
        }
    }
}
