namespace DbReplicationService.Domain.Entities;

public record class MetornetStatistics(
    int RecNo,
    string? Name,
    int? Address,
    int? Pax,
    int? Alarms,
    DateTime? TimeOfEvent,
    int? StatusCode,
    int? RndAlarms,
    int? MetorId
);
