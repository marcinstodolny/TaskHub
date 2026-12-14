using TaskHub.Domain.Entities;
using TaskHub.Domain.Enums;
using TaskHub.Domain.Policies;
using TaskHub.Domain.ValueObjects;
using Xunit;
using TaskStatus = TaskHub.Domain.Enums.TaskStatus;

namespace TaskHub.UnitTests;

public class TaskStatusTransitionTests
{
    private static readonly DateTime setupUtc = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    public static TheoryData<TaskStatus, TaskStatus, bool> Transitions => new()
    {
        { TaskStatus.Todo, TaskStatus.Todo, false },
        { TaskStatus.Todo, TaskStatus.InProgress, true },
        { TaskStatus.Todo, TaskStatus.Done, true },
        { TaskStatus.Todo, TaskStatus.Cancelled, true },

        { TaskStatus.InProgress, TaskStatus.Todo, true },
        { TaskStatus.InProgress, TaskStatus.InProgress, false },
        { TaskStatus.InProgress, TaskStatus.Done, true },
        { TaskStatus.InProgress, TaskStatus.Cancelled, true },

        { TaskStatus.Done, TaskStatus.Todo, false },
        { TaskStatus.Done, TaskStatus.InProgress, true },
        { TaskStatus.Done, TaskStatus.Done, false },
        { TaskStatus.Done, TaskStatus.Cancelled, false },

        { TaskStatus.Cancelled, TaskStatus.Todo, true },
        { TaskStatus.Cancelled, TaskStatus.InProgress, false },
        { TaskStatus.Cancelled, TaskStatus.Done, false },
        { TaskStatus.Cancelled, TaskStatus.Cancelled, false },

        { TaskStatus.Todo, (TaskStatus)(-1), false },
        { TaskStatus.Todo, (TaskStatus)99, false },
        { TaskStatus.InProgress, (TaskStatus)(-1), false },
        { TaskStatus.InProgress, (TaskStatus)99, false },
        { TaskStatus.Done, (TaskStatus)(-1), false },
        { TaskStatus.Done, (TaskStatus)99, false },
        { TaskStatus.Cancelled, (TaskStatus)(-1), false },
        { TaskStatus.Cancelled, (TaskStatus)99, false }
    };

    [Theory]
    [MemberData(nameof(Transitions))]
    public void CanTransition_ShouldMatchAllowedTransitions(TaskStatus source, TaskStatus target, bool allowed)
    {
        Assert.Equal(allowed, TaskStatusTransitionPolicy.CanTransition(source, target));
    }

    [Theory]
    [InlineData(TaskStatus.Todo, new[] { TaskStatus.InProgress, TaskStatus.Done, TaskStatus.Cancelled })]
    [InlineData(TaskStatus.InProgress, new[] { TaskStatus.Todo, TaskStatus.Done, TaskStatus.Cancelled })]
    [InlineData(TaskStatus.Done, new[] { TaskStatus.InProgress })]
    [InlineData(TaskStatus.Cancelled, new[] { TaskStatus.Todo })]
    public void GetAllowedTargetStatuses_ShouldReturnExactlyTheAllowedTargets(TaskStatus source, TaskStatus[] expected)
    {
        var targets = TaskStatusTransitionPolicy.GetAllowedTargetStatuses(source);

        Assert.Equal(expected.Order(), targets.Order());
    }

    [Theory]
    [InlineData((TaskStatus)(-1))]
    [InlineData((TaskStatus)99)]
    public void UnknownSource_ShouldHaveNoAllowedTransitions(TaskStatus source)
    {
        Assert.Empty(TaskStatusTransitionPolicy.GetAllowedTargetStatuses(source));
        Assert.False(TaskStatusTransitionPolicy.CanTransition(source, TaskStatus.Todo));
        Assert.False(TaskStatusTransitionPolicy.CanTransition(source, TaskStatus.InProgress));
        Assert.False(TaskStatusTransitionPolicy.CanTransition(source, TaskStatus.Done));
        Assert.False(TaskStatusTransitionPolicy.CanTransition(source, TaskStatus.Cancelled));
    }

    [Theory]
    [MemberData(nameof(Transitions))]
    public void UpdateStatus_ShouldChangeStatusOnlyWhenAllowed(TaskStatus source, TaskStatus target, bool allowed)
    {
        var taskItem = CreateTaskInStatus(source);

        var updateResult = taskItem.UpdateStatus(target, setupUtc.AddMinutes(1));

        if (allowed)
        {
            Assert.True(updateResult.IsSuccess);
            Assert.Equal(target, taskItem.Status);
        }
        else
        {
            Assert.True(updateResult.IsFailed);
            Assert.Equal(source, taskItem.Status);
        }
    }

    private static TaskItem CreateTaskInStatus(TaskStatus source)
    {
        var taskListId = new Guid("00000000-0000-0000-0000-000000000001");
        var title = TaskItemTitle.Create("Test task");
        Assert.True(title.IsSuccess);

        var creation = TaskItem.Create(taskListId, title.Value, null, TaskPriority.Normal);
        Assert.True(creation.IsSuccess);
        var taskItem = creation.Value;
        Assert.Equal(TaskStatus.Todo, taskItem.Status);

        if (source != TaskStatus.Todo)
        {
            var setupResult = taskItem.UpdateStatus(source, setupUtc);
            Assert.True(setupResult.IsSuccess);
            Assert.Equal(source, taskItem.Status);
        }

        return taskItem;
    }
}
