using Yumiko.Model.Enum;

namespace Yumiko.Model.Entities;

/// <param name="PrecipitationProbability">From 0 to 1.</param>
public sealed record DailyForecast(
    DateOnly Date,
    decimal TemperatureMin,
    decimal TemperatureMax,
    SkyCondition Condition,
    string? Description,
    decimal PrecipitationProbability);
