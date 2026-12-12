namespace FocusFlow.BLL.Services.Implementations.Planning;

public class TaskService : ITaskService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public TaskService(IUnitOfWork uow, IClock clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(string userId, DateOnly? date, string? status, CancellationToken cancellationToken = default)
    {
        try
        {
            var normalizedStatus = status?.Trim().ToLowerInvariant();
            if (normalizedStatus is not (null or "" or "all" or "open" or "done"))
            {
                throw new ValidationException("Status must be all, open or done.", new { field = "status" });
            }

            var tasks = await _uow.Tasks.GetForUserAsync(userId, date, normalizedStatus, cancellationToken);
            return tasks.Select(TaskMapper.ToDto).ToList();
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<TaskDto> CreateTaskAsync(string userId, CreateTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var task = new TaskItem
            {
                UserId = userId,
                Title = InputValidator.RequiredText(request.Title, "Title", 1, 200),
                Priority = InputValidator.Priority(request.Priority),
                Quadrant = InputValidator.Quadrant(request.Quadrant),
                DueDate = request.DueDate == default ? DateOnly.FromDateTime(_clock.UtcNow) : request.DueDate,
                IsDone = false,
                CreatedAt = _clock.UtcNow
            };

            await _uow.Tasks.AddAsync(task, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
            return TaskMapper.ToDto(task);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<TaskDto> UpdateTaskAsync(string userId, int taskId, UpdateTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var task = await _uow.Tasks.GetOwnedAsync(userId, taskId, cancellationToken)
                ?? throw new NotFoundException("Task not found.");

            task.Title = InputValidator.RequiredText(request.Title, "Title", 1, 200);
            task.Priority = InputValidator.Priority(request.Priority);
            task.Quadrant = InputValidator.Quadrant(request.Quadrant);
            task.DueDate = request.DueDate == default ? task.DueDate : request.DueDate;
            await _uow.SaveChangesAsync(cancellationToken);
            return TaskMapper.ToDto(task);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<TaskDto> SetDoneAsync(string userId, int taskId, SetTaskDoneRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var task = await _uow.Tasks.GetOwnedAsync(userId, taskId, cancellationToken)
                ?? throw new NotFoundException("Task not found.");

            if (request.IsDone && !task.IsDone)
            {
                task.IsDone = true;
                task.CompletedAt = _clock.UtcNow;
            }
            else if (!request.IsDone)
            {
                task.IsDone = false;
                task.CompletedAt = null;
            }

            await _uow.SaveChangesAsync(cancellationToken);
            return TaskMapper.ToDto(task);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task DeleteTaskAsync(string userId, int taskId, CancellationToken cancellationToken = default)
    {
        try
        {
            var task = await _uow.Tasks.GetOwnedAsync(userId, taskId, cancellationToken)
                ?? throw new NotFoundException("Task not found.");

            var sessionTasks = await _uow.Sessions.Query()
                .Where(s => s.Participants.Any(p => p.UserId == userId))
                .SelectMany(s => s.Participants)
                .Where(p => p.UserId == userId)
                .SelectMany(p => p.SessionTasks)
                .Where(st => st.TaskId == taskId)
                .ToListAsync(cancellationToken);
            if (sessionTasks.Count > 0)
            {
                throw new ConflictException("This task is part of a focus session. Remove it from the session first.", "task_in_session");
            }

            _uow.Tasks.Remove(task);
            await _uow.SaveChangesAsync(cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }
}
