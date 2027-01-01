using Engine.Ecs;
using Engine.Ecs.Systems;

using Xunit;

namespace Engine.Tests.Ecs;

public sealed class StateTests
{
    private readonly List<string> log = [];
    private readonly SystemScheduler<Phase> scheduler = new();
    private readonly World world = new();

    public StateTests()
    {
        this.world.AddState(Phase.Playing);
    }

    private enum Phase
    {
        Playing,
        Paused,
        Over
    }

    [Fact]
    public void ChangeHappensAfterAllSystems()
    {
        this.scheduler
            .Add(w => w.GetState<Phase>().QueueChange(Phase.Paused), Phase.Playing)
            .Add(_ => this.log.Add("playing"), Phase.Playing)
            .Add(_ => this.log.Add("paused"), Phase.Paused)
            .OnEnter(Phase.Paused, w => this.log.Add($"enter {w.GetState<Phase>().Current()}"))
            .OnExit(Phase.Playing, _ => this.log.Add("exit"))
            .OnEnter(Phase.Over, _ => this.log.Add("wrong"))
            .OnExit(Phase.Paused, _ => this.log.Add("wrong"));

        this.scheduler.Run(this.world);
        Assert.Equal(["playing", "exit", "enter Paused"], this.log);

        this.log.Clear();
        this.scheduler.Run(this.world);
        Assert.Equal(["paused"], this.log);
    }

    [Fact]
    public void LastRequestCounts()
    {
        this.scheduler
            .OnEnter(Phase.Paused, _ => this.log.Add("paused"))
            .OnEnter(Phase.Over, _ => this.log.Add("over"))
            .OnExit(Phase.Playing, _ => this.log.Add("exit"));

        this.world.GetState<Phase>().QueueChange(Phase.Paused);
        this.world.GetState<Phase>().QueueChange(Phase.Playing);
        this.scheduler.Run(this.world);
        Assert.Empty(this.log);

        this.world.GetState<Phase>().QueueChange(Phase.Paused);
        this.world.GetState<Phase>().QueueChange(Phase.Over);
        this.scheduler.Run(this.world);
        Assert.Equal(["exit", "over"], this.log);
    }

    [Fact]
    public void ChangeRequestedInHookHappensNextFrame()
    {
        this.scheduler
            .OnEnter(Phase.Paused, w => w.GetState<Phase>().QueueChange(Phase.Over))
            .OnEnter(Phase.Over, _ => this.log.Add("over"));
        this.world.GetState<Phase>().QueueChange(Phase.Paused);

        this.scheduler.Run(this.world);
        Assert.Equal(Phase.Paused, this.world.GetState<Phase>().Current());
        Assert.Empty(this.log);

        this.scheduler.Run(this.world);
        Assert.Equal(Phase.Over, this.world.GetState<Phase>().Current());
        Assert.Equal(["over"], this.log);
    }

    [Fact]
    public void EntityChangesInHooksAreApplied()
    {
        Entity e = this.world.CreateEntity();
        this.scheduler.OnEnter(Phase.Over, w => w.Commands.On(e).Add(new A(1)));
        this.world.GetState<Phase>().QueueChange(Phase.Over);

        this.scheduler.Run(this.world);

        Assert.Equal(1, this.world.Get<A>(e).Value);
    }
}