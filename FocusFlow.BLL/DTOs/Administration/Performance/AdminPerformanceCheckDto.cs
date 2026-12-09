namespace FocusFlow.BLL.DTOs.Administration.Performance;

public record AdminPerformanceCheckDto(
    DateTime CheckedAtUtc,
    string Mode,
    int Score,
    double DbLatencyMs,
    double ApiP95Ms,
    double ErrorRate,
    long MemoryMb);
