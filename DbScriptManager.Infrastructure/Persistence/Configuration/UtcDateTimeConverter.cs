using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DbScriptManager.Infrastructure.Persistence.Configuration;

/// <summary>
/// All times are stored as UTC. SQL Server's datetime2 doesn't remember that, so values read back
/// are marked UTC again; otherwise they serialize without "Z" and clients treat them as local time.
/// </summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    toDatabase => toDatabase.ToUniversalTime(),
    fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc));
