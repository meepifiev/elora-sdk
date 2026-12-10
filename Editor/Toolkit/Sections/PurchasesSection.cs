using System;
using Elora.SDK.Editor.Toolkit.Components;
using UnityEditor;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Sections
{
    public class PurchasesSection : SettingsListSection
    {
        private const string ProductsProperty = "_products";

        public PurchasesSection(ToolkitContext context) : base(context)
        {
        }

        public override ToolkitSectionId Id => ToolkitSectionId.Modules;

        public override ToolkitStatus Status => new ToolkitStatus(StatusKind.Information, "", "");

        protected override string TemplateName => "PurchasesSection";

        protected override void BuildContent()
        {
            Require<ToolkitButton>("add-product").clicked += AddProduct;
            VisualElement list = Require<VisualElement>("products");
            SerializedProperty products = Serialized.FindProperty(ProductsProperty);

            if (products.arraySize == 0)
            {
                list.Add(new EmptyState { TitleKey = "purchases.emptyTitle", IconName = "purchases" });
            }

            for (int index = 0; index < products.arraySize; index++)
            {
                list.Add(CreateProductCard(products, index));
            }

            if (Context.Project.Active != null && Context.Providers.IsUnsupported(Context.Project.Active.Payments == null ? null : Context.Project.Active.Payments.GetType()))
            {
                list.Add(new InlineMessage { Variant = InlineMessage.WarningVariant, Text = Context.Text("purchases.unsupportedWarning", Context.Project.Active.DisplayName) });
            }

            list.Add(GenerateConstantsRow());
            list.Insert(0, ProviderField("_payments"));
        }

        private VisualElement CreateProductCard(SerializedProperty products, int index)
        {
            SerializedProperty product = products.GetArrayElementAtIndex(index);
            SerializedProperty id = product.FindPropertyRelative("_id");
            Card card = new Card { Spacing = 12 };

            VisualElement header = Row(10);
            header.Add(TextLabel(string.IsNullOrEmpty(id.stringValue) ? "-" : id.stringValue, "elora-text", "elora-text--title", MonospaceFont.ClassName));
            header.Add(Spacer());
            IconButton delete = new IconButton("delete", 26);
            delete.clicked += () => RemoveElement(products, index);
            header.Add(delete);
            card.Add(header);

            VisualElement columns = Row(16);
            columns.AddToClassList("elora-row--start");

            VisualElement left = Column(8);
            left.AddToClassList("elora-basis");
            FieldRow idRow = new FieldRow("purchases.productId", 130);
            idRow.Add(TextInput(id, true, 0));
            left.Add(idRow);
            FieldRow typeRow = new FieldRow("purchases.type", 130);
            typeRow.Add(EnumInput<ProductType>(product.FindPropertyRelative("_type"), "purchases.types", 0));
            left.Add(typeRow);
            columns.Add(left);

            VisualElement right = Column(8);
            right.AddToClassList("elora-basis");
            FieldRow yandexRow = new FieldRow("purchases.yandexId", 130);
            yandexRow.Add(PlatformIdInput(product.FindPropertyRelative("_platformIds"), PlatformId.YandexGames));
            right.Add(yandexRow);
            FieldRow priceRow = new FieldRow("purchases.testPrice", 130);
            priceRow.Add(FloatInput(product.FindPropertyRelative("_testPrice"), 90));
            TextField currency = TextInput(product.FindPropertyRelative("_testCurrency"), false, 0);
            currency.style.marginLeft = 8;
            priceRow.Add(currency);
            right.Add(priceRow);
            columns.Add(right);

            card.Add(columns);
            return card;
        }

        private void AddProduct()
        {
            SerializedProperty products = Serialized.FindProperty(ProductsProperty);
            string id = UniqueId(products, "_id", "product");
            products.arraySize++;
            SerializedProperty added = products.GetArrayElementAtIndex(products.arraySize - 1);
            added.FindPropertyRelative("_id").stringValue = id;
            added.FindPropertyRelative("_type").enumValueIndex = (int)ProductType.NonConsumable;
            added.FindPropertyRelative("_platformIds").arraySize = 0;
            added.FindPropertyRelative("_testPrice").floatValue = 1f;
            added.FindPropertyRelative("_testCurrency").stringValue = "YAN";
            Apply(true);
            Context.Report(StatusKind.Success, "purchases.added", id);
        }
    }
}
