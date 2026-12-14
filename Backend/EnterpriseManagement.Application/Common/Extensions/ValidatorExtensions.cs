using EnterpriseManagement.Application.Common.Interfaces.Localization;
using FluentValidation;

namespace EnterpriseManagement.Application.Common.Extensions;

/// <summary>
/// Provides reusable, strongly typed FluentValidation extension methods backed by <see cref="ILocalizationService"/>.
/// </summary>
public static class ValidatorExtensions
{
    /// <summary>
    /// Validates that a string property is not null, empty, or whitespace.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> Required<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string fieldName,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.NotEmpty(),
            localizer,
            "Required",
            [fieldName],
            when);
    }

    /// <summary>
    /// Validates that a property is not null without treating numeric zero as empty.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> Required<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        string fieldName,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.NotNull(),
            localizer,
            "Required",
            [fieldName],
            when);
    }

    /// <summary>
    /// Validates that a string property does not exceed the specified maximum length.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="maxLength">The maximum allowed character length.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> MaxLengthValidation<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string fieldName,
        int maxLength,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.MaximumLength(maxLength),
            localizer,
            "MaxLength",
            [fieldName, maxLength],
            when);
    }

    /// <summary>
    /// Validates that a string property meets the specified minimum length.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="minLength">The minimum required character length.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> MinLengthValidation<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string fieldName,
        int minLength,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.MinimumLength(minLength),
            localizer,
            "MinLength",
            [fieldName, minLength],
            when);
    }

    /// <summary>
    /// Validates that a string property length falls within the specified inclusive range.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="minLength">The minimum required character length.</param>
    /// <param name="maxLength">The maximum allowed character length.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> LengthValidation<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string fieldName,
        int minLength,
        int maxLength,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.Length(minLength, maxLength),
            localizer,
            "Length",
            [fieldName, minLength, maxLength],
            when);
    }

    /// <summary>
    /// Validates that a comparable property is strictly greater than the specified threshold.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="valueToCompare">The threshold value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> GreaterThanValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        string fieldName,
        TProperty valueToCompare,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.GreaterThan(valueToCompare),
            localizer,
            "GreaterThan",
            [fieldName, valueToCompare],
            when);
    }

    /// <summary>
    /// Validates that a nullable value-type property, when present, is strictly greater than the specified threshold.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="valueToCompare">The threshold value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThanValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        string fieldName,
        TProperty valueToCompare,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.GreaterThan(valueToCompare),
            localizer,
            "GreaterThan",
            [fieldName, valueToCompare],
            when);
    }

    /// <summary>
    /// Validates that a comparable property is greater than or equal to the specified threshold.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="valueToCompare">The threshold value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> GreaterThanOrEqualValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        string fieldName,
        TProperty valueToCompare,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.GreaterThanOrEqualTo(valueToCompare),
            localizer,
            "GreaterThanOrEqual",
            [fieldName, valueToCompare],
            when);
    }

    /// <summary>
    /// Validates that a nullable value-type property, when present, is greater than or equal to the specified threshold.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="valueToCompare">The threshold value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty?> GreaterThanOrEqualValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        string fieldName,
        TProperty valueToCompare,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.GreaterThanOrEqualTo(valueToCompare),
            localizer,
            "GreaterThanOrEqual",
            [fieldName, valueToCompare],
            when);
    }

    /// <summary>
    /// Validates that a comparable property is strictly less than the specified threshold.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="valueToCompare">The threshold value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> LessThanValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        string fieldName,
        TProperty valueToCompare,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.LessThan(valueToCompare),
            localizer,
            "LessThan",
            [fieldName, valueToCompare],
            when);
    }

    /// <summary>
    /// Validates that a nullable value-type property, when present, is strictly less than the specified threshold.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="valueToCompare">The threshold value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty?> LessThanValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        string fieldName,
        TProperty valueToCompare,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.LessThan(valueToCompare),
            localizer,
            "LessThan",
            [fieldName, valueToCompare],
            when);
    }

    /// <summary>
    /// Validates that a comparable property is less than or equal to the specified threshold.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="valueToCompare">The threshold value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> LessThanOrEqualValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        string fieldName,
        TProperty valueToCompare,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.LessThanOrEqualTo(valueToCompare),
            localizer,
            "LessThanOrEqual",
            [fieldName, valueToCompare],
            when);
    }

    /// <summary>
    /// Validates that a nullable value-type property, when present, is less than or equal to the specified threshold.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="valueToCompare">The threshold value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty?> LessThanOrEqualValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        string fieldName,
        TProperty valueToCompare,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.LessThanOrEqualTo(valueToCompare),
            localizer,
            "LessThanOrEqual",
            [fieldName, valueToCompare],
            when);
    }

    /// <summary>
    /// Validates that a comparable property is at least the specified minimum value.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="minValue">The minimum allowed value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> MinValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        string fieldName,
        TProperty minValue,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.GreaterThanOrEqualTo(minValue),
            localizer,
            "Min",
            [fieldName, minValue],
            when);
    }

    /// <summary>
    /// Validates that a nullable value-type property, when present, is at least the specified minimum value.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="minValue">The minimum allowed value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty?> MinValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        string fieldName,
        TProperty minValue,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.GreaterThanOrEqualTo(minValue),
            localizer,
            "Min",
            [fieldName, minValue],
            when);
    }

    /// <summary>
    /// Validates that a comparable property is at most the specified maximum value.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="maxValue">The maximum allowed value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> MaxValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        string fieldName,
        TProperty maxValue,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.LessThanOrEqualTo(maxValue),
            localizer,
            "Max",
            [fieldName, maxValue],
            when);
    }

    /// <summary>
    /// Validates that a nullable value-type property, when present, is at most the specified maximum value.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="maxValue">The maximum allowed value.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty?> MaxValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        string fieldName,
        TProperty maxValue,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.LessThanOrEqualTo(maxValue),
            localizer,
            "Max",
            [fieldName, maxValue],
            when);
    }

    /// <summary>
    /// Validates that a string property, when present, is a valid email address.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> EmailAddressValidation<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string fieldName,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.EmailAddress(),
            localizer,
            "Email",
            [fieldName],
            when);
    }

    /// <summary>
    /// Validates that an enum property has a defined value in <typeparamref name="TEnum"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TEnum> ValidEnumValidation<T, TEnum>(
        this IRuleBuilder<T, TEnum> ruleBuilder,
        string fieldName,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TEnum : struct, Enum
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.IsInEnum(),
            localizer,
            "ValidEnum",
            [fieldName],
            when);
    }

    /// <summary>
    /// Validates that a nullable enum property, when present, has a defined value in <typeparamref name="TEnum"/>.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TEnum?> ValidEnumValidation<T, TEnum>(
        this IRuleBuilder<T, TEnum?> ruleBuilder,
        string fieldName,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TEnum : struct, Enum
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.IsInEnum(),
            localizer,
            "ValidEnum",
            [fieldName],
            when);
    }

    /// <summary>
    /// Validates that a comparable property falls within the specified inclusive range.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> InclusiveBetweenValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        string fieldName,
        TProperty from,
        TProperty to,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.InclusiveBetween(from, to),
            localizer,
            "InclusiveBetween",
            [fieldName, from, to],
            when);
    }

    /// <summary>
    /// Validates that a nullable value-type property, when present, falls within the specified inclusive range.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty?> InclusiveBetweenValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        string fieldName,
        TProperty from,
        TProperty to,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.InclusiveBetween(from, to),
            localizer,
            "InclusiveBetween",
            [fieldName, from, to],
            when);
    }

    /// <summary>
    /// Validates that a comparable property falls strictly within the specified exclusive range.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable property type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> ExclusiveBetweenValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty> ruleBuilder,
        string fieldName,
        TProperty from,
        TProperty to,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.ExclusiveBetween(from, to),
            localizer,
            "ExclusiveBetween",
            [fieldName, from, to],
            when);
    }

    /// <summary>
    /// Validates that a nullable value-type property, when present, falls strictly within the specified exclusive range.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <typeparam name="TProperty">The comparable value type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="fieldName">The display name or key of the field for localization.</param>
    /// <param name="from">The exclusive lower bound.</param>
    /// <param name="to">The exclusive upper bound.</param>
    /// <param name="localizer">The localization service.</param>
    /// <param name="when">An optional condition applied only to this validator.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty?> ExclusiveBetweenValidation<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        string fieldName,
        TProperty from,
        TProperty to,
        ILocalizationService localizer,
        Func<T, bool>? when = null)
        where TProperty : struct, IComparable<TProperty>, IComparable
    {
        ValidateArguments(ruleBuilder, fieldName, localizer);

        return ApplyRule(
            ruleBuilder.ExclusiveBetween(from, to),
            localizer,
            "ExclusiveBetween",
            [fieldName, from, to],
            when);
    }

    private static void ValidateArguments<T, TProperty>(
        IRuleBuilder<T, TProperty> ruleBuilder,
        string fieldName,
        ILocalizationService localizer)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        ArgumentNullException.ThrowIfNull(localizer);
    }

    private static IRuleBuilderOptions<T, TProperty> ApplyRule<T, TProperty>(
        IRuleBuilderOptions<T, TProperty> options,
        ILocalizationService localizer,
        string localizationKey,
        object?[] args,
        Func<T, bool>? when)
    {
        options = options.WithMessage(_ => localizer.L(localizationKey, args));

        if (when is not null)
        {
            options = options.When(when, ApplyConditionTo.CurrentValidator);
        }

        return options;
    }
}
