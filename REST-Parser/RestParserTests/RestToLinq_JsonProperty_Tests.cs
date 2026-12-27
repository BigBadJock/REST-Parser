using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using REST_Parser;
using REST_Parser.Exceptions;
using REST_Parser.ExpressionGenerators;
using System.Linq;
using System.Text.Json.Serialization;

namespace RestParserTests
{
    [TestClass]
    public class RestToLinq_JsonProperty_Tests
    {
        private class JsonItem : TestItem
        {
            [JsonProperty("display_name")]
            public string DisplayName { get; set; }

            [JsonProperty(PropertyName = "item_count")]
            public int? Count { get; set; }

            [JsonPropertyName("product_code")]
            public int Code { get; set; }

            [JsonProperty("Id")]
            public int AlternateId { get; set; }

            [JsonProperty("shared")]
            public int Left { get; set; }

            [JsonProperty("SHARED")]
            public int Right { get; set; }
        }

        private IQueryable<JsonItem> data;
        private RestToLinqParser<JsonItem> parser;

        [TestInitialize]
        public void Initialize()
        {
            data = new[]
            {
                new JsonItem { Id = 1, DisplayName = "Pear", Code = 11, Count = 5 },
                new JsonItem { Id = 2, DisplayName = "Apple", Code = 12 },
                new JsonItem { Id = 3, DisplayName = "Peach", Code = 13, Count = 2 }
            }.AsQueryable();

            parser = new RestToLinqParser<JsonItem>(
                new StringExpressionGenerator<JsonItem>(),
                new IntExpressionGenerator<JsonItem>(),
                new DateExpressionGenerator<JsonItem>(),
                new DoubleExpressionGenerator<JsonItem>(),
                new DecimalExpressionGenerator<JsonItem>(),
                new BooleanExpressionGenerator<JsonItem>(),
                new GuidExpressionGenerator<JsonItem>());
        }

        [TestMethod]
        [DataRow("display_name=Apple", new[] { 2 })]
        [DataRow("DISPLAY_NAME[contains]=Pe", new[] { 1, 3 })]
        [DataRow("item_count[ge]=3", new[] { 1 })]
        [DataRow("product_code[in]=11,13", new[] { 1, 3 })]
        [DataRow("display_name=Apple|item_count=2", new[] { 2, 3 })]
        [DataRow("$sort_by[asc]=display_name", new[] { 2, 3, 1 })]
        [DataRow("$sort_by[desc]=item_count", new[] { 1, 3, 2 })]
        [DataRow("DisplayName=Apple", new[] { 2 })]
        [DataRow("id=1", new[] { 1 })]
        public void JsonNames_FilterAndSort(string query, int[] expected)
        {
            CollectionAssert.AreEqual(expected, parser.Run(data, query).Data.Select(item => item.Id).ToArray());
        }

        [TestMethod]
        [DataRow("shared=1")]
        [DataRow("$sort_by=SHARED")]
        [DataRow("missing_name=1")]
        public void AmbiguousOrUnknownName_ThrowsInvalidField(string query)
        {
            Assert.ThrowsException<REST_InvalidFieldnameException>(() => parser.Parse(query));
        }
    }
}
