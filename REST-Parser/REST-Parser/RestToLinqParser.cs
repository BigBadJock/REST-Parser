using REST_Parser.Exceptions;
using REST_Parser.ExpressionGenerators;
using REST_Parser.ExpressionGenerators.Interfaces;
using REST_Parser.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json.Serialization;

namespace REST_Parser
{
    /// <summary>
    /// Implementation of <see cref="IRestToLinqParser{T}"/> that parses REST query strings and converts them into LINQ expressions.
    /// Supports filtering, sorting, and pagination with security limits.
    /// </summary>
    /// <typeparam name="T">The entity type to query against.</typeparam>
    public class RestToLinqParser<T> : IRestToLinqParser<T>
    {
        private const int MAX_PAGE_SIZE = 1000;
        private const int MAX_CONDITIONS = 50;
        private const int MAX_QUERY_LENGTH = 2000;
        private const string DEFAULT_SORT_FIELD = "Id";
        private const string PAGE_PARAM = "$PAGE";
        private const string PAGESIZE_PARAM = "$PAGESIZE";
        private const string ASC_ORDER = "ASC";
        private const string DESC_ORDER = "DESC";
        private const char OR_SEPARATOR = '|';
        private const char IN_SEPARATOR = ',';
        private const string IN_OPERATOR = "in";

        private static readonly Dictionary<string, string> jsonPropertyNames = GetJsonPropertyNames();

        private readonly IStringExpressionGenerator<T> stringExpressionGenerator;
        private readonly IIntExpressionGenerator<T> intExpressionGenerator;
        private readonly IDateExpressionGenerator<T> dateExpressionGenerator;
        private readonly IDoubleExpressionGenerator<T> doubleExpressionGenerator;
        private readonly IDecimalExpressionGenerator<T> decimalExpressionGenerator;
        private readonly IBooleanExpressionGenerator<T> booleanExpressionGenerator;
        private readonly IGuidExpressionGenerator<T> guidExpressionGenerator;
        private readonly IDateTimeOffsetExpressionGenerator<T> dateTimeOffsetExpressionGenerator;
        private readonly INumericExpressionGenerator<T> numericExpressionGenerator;
        private readonly IEnumExpressionGenerator<T> enumExpressionGenerator;
        private readonly IDateOnlyExpressionGenerator<T> dateOnlyExpressionGenerator;
        private readonly ITimeOnlyExpressionGenerator<T> timeOnlyExpressionGenerator;
        private readonly ITimeSpanExpressionGenerator<T> timeSpanExpressionGenerator;

        /// <summary>
        /// Initializes a new instance of the <see cref="RestToLinqParser{T}"/> class, using the default
        /// generators for DateTimeOffset, numeric (long, float, short, byte, ...), enum, DateOnly, TimeOnly and TimeSpan fields.
        /// </summary>
        /// <param name="stringExpressionGenerator">Generator for string field expressions.</param>
        /// <param name="intExpressionGenerator">Generator for integer field expressions.</param>
        /// <param name="dateExpressionGenerator">Generator for DateTime field expressions.</param>
        /// <param name="doubleExpressionGenerator">Generator for double field expressions.</param>
        /// <param name="decimalExpressionGenerator">Generator for decimal field expressions.</param>
        /// <param name="booleanExpressionGenerator">Generator for boolean field expressions.</param>
        /// <param name="guidExpressionGenerator">Generator for Guid field expressions.</param>
        public RestToLinqParser(IStringExpressionGenerator<T> stringExpressionGenerator, IIntExpressionGenerator<T> intExpressionGenerator, IDateExpressionGenerator<T> dateExpressionGenerator, IDoubleExpressionGenerator<T> doubleExpressionGenerator, IDecimalExpressionGenerator<T> decimalExpressionGenerator, IBooleanExpressionGenerator<T> booleanExpressionGenerator, IGuidExpressionGenerator<T> guidExpressionGenerator)
            : this(stringExpressionGenerator, intExpressionGenerator, dateExpressionGenerator, doubleExpressionGenerator, decimalExpressionGenerator, booleanExpressionGenerator, guidExpressionGenerator, new DateTimeOffsetExpressionGenerator<T>())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="RestToLinqParser{T}"/> class, using the default
        /// generators for numeric (long, float, short, byte, ...), enum, DateOnly, TimeOnly and TimeSpan fields.
        /// </summary>
        /// <param name="stringExpressionGenerator">Generator for string field expressions.</param>
        /// <param name="intExpressionGenerator">Generator for integer field expressions.</param>
        /// <param name="dateExpressionGenerator">Generator for DateTime field expressions.</param>
        /// <param name="doubleExpressionGenerator">Generator for double field expressions.</param>
        /// <param name="decimalExpressionGenerator">Generator for decimal field expressions.</param>
        /// <param name="booleanExpressionGenerator">Generator for boolean field expressions.</param>
        /// <param name="guidExpressionGenerator">Generator for Guid field expressions.</param>
        /// <param name="dateTimeOffsetExpressionGenerator">Generator for DateTimeOffset field expressions.</param>
        public RestToLinqParser(IStringExpressionGenerator<T> stringExpressionGenerator, IIntExpressionGenerator<T> intExpressionGenerator, IDateExpressionGenerator<T> dateExpressionGenerator, IDoubleExpressionGenerator<T> doubleExpressionGenerator, IDecimalExpressionGenerator<T> decimalExpressionGenerator, IBooleanExpressionGenerator<T> booleanExpressionGenerator, IGuidExpressionGenerator<T> guidExpressionGenerator, IDateTimeOffsetExpressionGenerator<T> dateTimeOffsetExpressionGenerator)
            : this(stringExpressionGenerator, intExpressionGenerator, dateExpressionGenerator, doubleExpressionGenerator, decimalExpressionGenerator, booleanExpressionGenerator, guidExpressionGenerator, dateTimeOffsetExpressionGenerator,
                  new NumericExpressionGenerator<T>(), new EnumExpressionGenerator<T>(), new DateOnlyExpressionGenerator<T>(), new TimeOnlyExpressionGenerator<T>(), new TimeSpanExpressionGenerator<T>())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="RestToLinqParser{T}"/> class.
        /// </summary>
        /// <param name="stringExpressionGenerator">Generator for string field expressions.</param>
        /// <param name="intExpressionGenerator">Generator for integer field expressions.</param>
        /// <param name="dateExpressionGenerator">Generator for DateTime field expressions.</param>
        /// <param name="doubleExpressionGenerator">Generator for double field expressions.</param>
        /// <param name="decimalExpressionGenerator">Generator for decimal field expressions.</param>
        /// <param name="booleanExpressionGenerator">Generator for boolean field expressions.</param>
        /// <param name="guidExpressionGenerator">Generator for Guid field expressions.</param>
        /// <param name="dateTimeOffsetExpressionGenerator">Generator for DateTimeOffset field expressions.</param>
        /// <param name="numericExpressionGenerator">Generator for long, float, short, byte, sbyte, ushort, uint and ulong field expressions.</param>
        /// <param name="enumExpressionGenerator">Generator for enum field expressions.</param>
        /// <param name="dateOnlyExpressionGenerator">Generator for DateOnly field expressions.</param>
        /// <param name="timeOnlyExpressionGenerator">Generator for TimeOnly field expressions.</param>
        /// <param name="timeSpanExpressionGenerator">Generator for TimeSpan field expressions.</param>
        public RestToLinqParser(IStringExpressionGenerator<T> stringExpressionGenerator, IIntExpressionGenerator<T> intExpressionGenerator, IDateExpressionGenerator<T> dateExpressionGenerator, IDoubleExpressionGenerator<T> doubleExpressionGenerator, IDecimalExpressionGenerator<T> decimalExpressionGenerator, IBooleanExpressionGenerator<T> booleanExpressionGenerator, IGuidExpressionGenerator<T> guidExpressionGenerator, IDateTimeOffsetExpressionGenerator<T> dateTimeOffsetExpressionGenerator,
            INumericExpressionGenerator<T> numericExpressionGenerator, IEnumExpressionGenerator<T> enumExpressionGenerator, IDateOnlyExpressionGenerator<T> dateOnlyExpressionGenerator, ITimeOnlyExpressionGenerator<T> timeOnlyExpressionGenerator, ITimeSpanExpressionGenerator<T> timeSpanExpressionGenerator)
        {
            this.numericExpressionGenerator = numericExpressionGenerator;
            this.enumExpressionGenerator = enumExpressionGenerator;
            this.dateOnlyExpressionGenerator = dateOnlyExpressionGenerator;
            this.timeOnlyExpressionGenerator = timeOnlyExpressionGenerator;
            this.timeSpanExpressionGenerator = timeSpanExpressionGenerator;
            this.dateTimeOffsetExpressionGenerator = dateTimeOffsetExpressionGenerator;
            this.stringExpressionGenerator = stringExpressionGenerator;
            this.intExpressionGenerator = intExpressionGenerator;
            this.dateExpressionGenerator = dateExpressionGenerator;
            this.doubleExpressionGenerator = doubleExpressionGenerator;
            this.decimalExpressionGenerator = decimalExpressionGenerator;
            this.booleanExpressionGenerator = booleanExpressionGenerator;
            this.guidExpressionGenerator = guidExpressionGenerator;
        }

        /// <inheritdoc/>
        public RestResult<T> Parse(string request)
        {
            if (request != null && request.Length > MAX_QUERY_LENGTH)
            {
                throw new ArgumentException($"Query exceeds maximum length of {MAX_QUERY_LENGTH}");
            }

            RestResult<T> result = new RestResult<T>();
            if (!string.IsNullOrWhiteSpace(request))
            {
                List<Expression<Func<T, bool>>> linqConditions = new List<Expression<Func<T, bool>>>();
                List<SortBy<T>> sortOrder = new List<SortBy<T>>();
                string[] conditions = GetConditions(request);

                if (conditions.Length > MAX_CONDITIONS)
                {
                    throw new ArgumentException($"Query exceeds maximum of {MAX_CONDITIONS} conditions");
                }

                // OR alternatives and [in] values each count towards MAX_CONDITIONS
                int comparisonCount = 0;
                foreach (string condition in conditions)
                {
                    if (condition.Contains(OR_SEPARATOR))
                    {
                        linqConditions.Add(ParseOrCondition(condition, ref comparisonCount));
                    }
                    else if (IsSortCondition(condition))
                    {
                        sortOrder.Add(ParseSortCondition(condition));
                    }
                    else if (IsPageCondition(condition))
                    {
                        result = ParsePageCondition(result, condition);
                    }
                    else if (!string.IsNullOrWhiteSpace(condition))
                    {
                        ParameterExpression parameter = Expression.Parameter(typeof(T), "p");
                        Expression body = ParseCondition(condition, parameter, ref comparisonCount);
                        linqConditions.Add(Expression.Lambda<Func<T, bool>>(body, parameter));
                    }
                }

                if (sortOrder.Count == 0)
                {
                    AddDefaultSortIfAvailable(sortOrder);
                }

                result.Expressions = linqConditions;
                result.SortOrder = sortOrder;
            }
            else
            {
                List<SortBy<T>> sortOrder = new List<SortBy<T>>();
                AddDefaultSortIfAvailable(sortOrder);
                result.SortOrder = sortOrder;

            }
            return result;
        }

        private void AddDefaultSortIfAvailable(List<SortBy<T>> sortOrder)
        {
            string defaultSortField = GetDefaultSortField();
            if (!string.IsNullOrWhiteSpace(defaultSortField))
            {
                sortOrder.Add(ParseSortCondition($"$sort_by={defaultSortField}"));
            }
        }

        private string GetDefaultSortField()
        {
            var property = typeof(T)
                .GetProperties()
                .FirstOrDefault(p => string.Equals(p.Name, DEFAULT_SORT_FIELD, StringComparison.OrdinalIgnoreCase));

            return property?.Name;
        }

        private static Dictionary<string, string> GetJsonPropertyNames()
        {
            var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
            var properties = typeof(T).GetProperties(flags);
            var clrNames = properties.Select(p => p.Name).Concat(typeof(T).GetFields(flags).Select(f => f.Name))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var property in properties)
            {
                if (property.GetMethod?.IsPublic != true || property.GetIndexParameters().Length != 0)
                    continue;

                foreach (var attribute in property.CustomAttributes)
                {
                    // Read the metadata so Newtonsoft.Json stays optional for parser consumers.
                    if (attribute.AttributeType != typeof(JsonPropertyNameAttribute) &&
                        attribute.AttributeType.FullName != "Newtonsoft.Json.JsonPropertyAttribute")
                        continue;

                    string alias = attribute.ConstructorArguments.FirstOrDefault().Value as string;
                    foreach (var argument in attribute.NamedArguments)
                    {
                        if (argument.MemberName == "PropertyName")
                            alias = argument.TypedValue.Value as string;
                    }

                    if (string.IsNullOrWhiteSpace(alias) || clrNames.Contains(alias))
                        continue;

                    // Reject an ambiguous alias only when a query actually uses it.
                    aliases[alias] = aliases.TryGetValue(alias, out string name) && name != property.Name
                        ? null : property.Name;
                }
            }
            return aliases;
        }

        private static string ResolveFieldName(string field)
        {
            if (!jsonPropertyNames.TryGetValue(field, out string name))
                return field;

            return name ?? throw new REST_InvalidFieldnameException(field);
        }

        private bool IsPageCondition(string condition)
        {
            return condition.ToUpper().Contains("$PAGE");
        }

        private RestResult<T> ParsePageCondition(RestResult<T> result, string condition)
        {
            string p = string.Empty;
            string value = string.Empty;

            GetCondition(condition, out p, out var ignore, out value);

            string upperParam = p.ToUpper();
            if (upperParam == PAGE_PARAM)
            {
                if (!int.TryParse(value, out int pageValue) || pageValue < 1)
                {
                    throw new REST_InvalidValueException(p, value);
                }
                result.Page = pageValue;
            }
            else if (upperParam == PAGESIZE_PARAM)
            {
                if (!int.TryParse(value, out int pageSizeValue) || pageSizeValue < 1)
                {
                    throw new REST_InvalidValueException(p, value);
                }
                result.PageSize = pageSizeValue > MAX_PAGE_SIZE ? MAX_PAGE_SIZE : pageSizeValue;
            }
            return result;

        }

        private SortBy<T> ParseSortCondition(string condition)
        {
            string sort = string.Empty;
            string sortOrder = string.Empty;
            string field = string.Empty;
            ParameterExpression parameter;

            parameter = Expression.Parameter(typeof(T), "p");
            GetCondition(condition, out sort, out sortOrder, out field);
            field = ResolveFieldName(field);

            if (string.IsNullOrWhiteSpace(sortOrder))
            {
                sortOrder = ASC_ORDER;
            }

            Expression<Func<T, object>> expression;
            try
            {
                expression = Expression.Lambda<Func<T, object>>(Expression.Convert(Expression.Property(parameter, field), typeof(object)), parameter);
            }
            catch (Exception ex)
            {
                throw new REST_InvalidFieldnameException(field, ex);
            }

            return new SortBy<T> { Expression = expression, Ascending = (sortOrder.ToUpper() == ASC_ORDER) };
        }

        private bool IsSortCondition(string condition)
        {
            return condition.ToUpper().Contains("$SORT_BY");
        }

        protected internal string[] GetConditions(string request)
        {
            string[] conditions;
            conditions = request.Split('&');
            return conditions;
        }

        /// <summary>
        /// Parses a condition such as <c>status=Active|price[lt]=10</c> into a single expression that matches
        /// when any of the alternatives match.
        /// </summary>
        private Expression<Func<T, bool>> ParseOrCondition(string condition, ref int comparisonCount)
        {
            ParameterExpression parameter = Expression.Parameter(typeof(T), "p");
            Expression body = null;
            foreach (string alternative in condition.Split(OR_SEPARATOR))
            {
                if (string.IsNullOrWhiteSpace(alternative) || IsSortCondition(alternative) || IsPageCondition(alternative))
                {
                    throw new ArgumentException($"Invalid OR condition: {condition}");
                }

                Expression alternativeBody = ParseCondition(alternative, parameter, ref comparisonCount);
                body = body == null ? alternativeBody : Expression.OrElse(body, alternativeBody);
            }
            return Expression.Lambda<Func<T, bool>>(body, parameter);
        }

        /// <summary>
        /// Parses a single condition into a boolean expression over <paramref name="parameter"/>, so that
        /// several conditions can be combined into one lambda.
        /// </summary>
        private Expression ParseCondition(string condition, ParameterExpression parameter, ref int comparisonCount)
        {
            GetCondition(condition, out string field, out string restOperator, out string value);
            field = ResolveFieldName(field);

            if (restOperator != IN_OPERATOR)
            {
                CountComparison(ref comparisonCount);
                return GetExpression(parameter, field, restOperator, value).Body;
            }

            // field[in]=a,b,c is shorthand for field=a|field=b|field=c
            Expression body = null;
            foreach (string item in value.Split(IN_SEPARATOR))
            {
                CountComparison(ref comparisonCount);
                Expression itemBody = GetExpression(parameter, field, "eq", item.Trim()).Body;
                body = body == null ? itemBody : Expression.OrElse(body, itemBody);
            }
            return body;
        }

        private static void CountComparison(ref int comparisonCount)
        {
            comparisonCount++;
            if (comparisonCount > MAX_CONDITIONS)
            {
                throw new ArgumentException($"Query exceeds maximum of {MAX_CONDITIONS} conditions");
            }
        }

        private Expression<Func<T, bool>> GetExpression(ParameterExpression parameter, string field, string restOperator, string value)
        {
            Type paramType;
            try
            {
                paramType = Expression.PropertyOrField(parameter, field).Type;

                if (paramType.IsGenericType && paramType.GetGenericTypeDefinition() == typeof(Nullable<>))
                {
                    paramType = Nullable.GetUnderlyingType(paramType);
                }

            }
            catch (Exception ex)
            {
                throw new REST_InvalidFieldnameException(field, ex);

            }

            if (string.IsNullOrEmpty(restOperator))
            {
                restOperator = "eq";
            }

            // enums report their underlying TypeCode (e.g. Int32), so they must be routed before the switch
            if (paramType.IsEnum)
            {
                return this.enumExpressionGenerator.GetExpression(restOperator, parameter, field, value);
            }

            switch (Type.GetTypeCode(paramType))
            {
                case TypeCode.String:
                    return this.stringExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                case TypeCode.Int32:
                    return this.intExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                case TypeCode.DateTime:
                    return this.dateExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                case TypeCode.Double:
                    return this.doubleExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                case TypeCode.Decimal:
                    return this.decimalExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                case TypeCode.Boolean:
                    return this.booleanExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                case TypeCode.Int64:
                case TypeCode.Single:
                case TypeCode.Int16:
                case TypeCode.Byte:
                case TypeCode.SByte:
                case TypeCode.UInt16:
                case TypeCode.UInt32:
                case TypeCode.UInt64:
                    return this.numericExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                case TypeCode.Object:
                    if (paramType == typeof(Guid))
                    {
                        return this.guidExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                    }
                    if (paramType == typeof(DateTimeOffset))
                    {
                        return this.dateTimeOffsetExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                    }
                    if (paramType == typeof(DateOnly))
                    {
                        return this.dateOnlyExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                    }
                    if (paramType == typeof(TimeOnly))
                    {
                        return this.timeOnlyExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                    }
                    if (paramType == typeof(TimeSpan))
                    {
                        return this.timeSpanExpressionGenerator.GetExpression(restOperator, parameter, field, value);
                    }
                    throw new REST_InvalidFieldnameException(field);
                default:
                    throw new REST_InvalidFieldnameException(field);
            }

        }

        protected internal string ExtractOperator(string query)
        {
            int start = query.IndexOf("[") + 1;
            int end = query.IndexOf("]");
            int length = end - start;
            string op = query.Substring(start, length).Trim();
            return op;
        }

        protected internal void GetCondition(string condition, out string field, out string restOperator, out string value)
        {
            ArgumentNullException.ThrowIfNull(condition);

            string[] sides = condition.Split('=', 2);
            if (sides.Length < 2)
            {
                throw new ArgumentException($"Invalid condition format: {condition}");
            }

            restOperator = "";
            if (sides[0].Contains("["))
            {
                field = (sides[0].Substring(0, sides[0].IndexOf("["))).Trim();
                restOperator = ExtractOperator(sides[0]);
            }
            else
            {
                field = sides[0].Trim();
            }
            value = sides[1].Trim();
        }

        /// <inheritdoc/>
        public RestResult<T> Run(IQueryable<T> source, string rest)
        {
            RestResult<T> restResult = this.Parse(rest);

            IQueryable<T> selectedData = source;
            IOrderedQueryable<T> orderedData = null;
            if (restResult.Expressions != null)
            {
                restResult.Expressions.ForEach(delegate (Expression<Func<T, bool>> where)
                {
                    if (where != null)
                        selectedData = selectedData.Where(where);
                });
            }
            bool firstSort = true;
            if (restResult.SortOrder != null)
            {
                restResult.SortOrder.ForEach(delegate (SortBy<T> sortBy)
                {
                    if (firstSort)
                    {
                        if (sortBy.Ascending)
                        {
                            orderedData = selectedData.OrderBy<T, object>(sortBy.Expression);
                        }
                        else
                        {
                            orderedData = selectedData.OrderByDescending<T, object>(sortBy.Expression);
                        }
                        firstSort = false;
                    }
                    else
                    {
                        if (sortBy.Ascending)
                        {
                            orderedData = orderedData.ThenBy<T, object>(sortBy.Expression);
                        }
                        else
                        {
                            orderedData = orderedData.ThenByDescending<T, object>(sortBy.Expression);
                        }
                    }

                });
            }

            IQueryable<T> resultData = firstSort ? selectedData : orderedData;

            if (restResult.Page > 0 || restResult.PageSize > 0)
            {
                restResult.Page = restResult.Page == 0 ? 1 : restResult.Page;
                restResult.PageSize = restResult.PageSize == 0 ? 25 : restResult.PageSize;

                var totalCount = resultData.Count();
                var pageCount = totalCount / restResult.PageSize;
                if (pageCount * restResult.PageSize < totalCount) pageCount += 1;
                if (restResult.Page > pageCount) restResult.Page = pageCount == 0 ? 1 : pageCount;
                restResult.PageCount = pageCount;
                restResult.TotalCount = totalCount;

                resultData = resultData.Skip(restResult.PageSize * (restResult.Page - 1)).Take(restResult.PageSize);
            }

            restResult.Data = resultData;

            return restResult;
        }


    }
}
