using NUnit.Framework;
using Yakchonara.PortfolioSample.Elemental;
using Yakchonara.PortfolioSample.Facility;
using Yakchonara.PortfolioSample.SceneFlow;

namespace Yakchonara.PortfolioSample.Tests;

public class FacilityTests
{
    private static BathFacility CreateBath(int capacity = 1) =>
        new(1, "Bath", capacity, 2, new BathTemperatureController(36, 40, 2));

    [TestCase(1, "A", TestName = "Full facility preserves the queue for retry")]
    [TestCase(2, "B", TestName = "Duplicate occupant preserves the queue for retry")]
    public void RejectedAssignmentKeepsFifoOrder(int capacity, string occupant)
    {
        var bath = CreateBath(capacity);
        var first = new HerbRequest("B", "warm");
        var second = new HerbRequest("C", "warm");
        Assert.That(bath.TryAssignHerb(new(occupant, "warm")).Success);
        Assert.That(bath.EnqueueHerb(first).Success);
        Assert.That(bath.EnqueueHerb(second).Success);

        var rejected = bath.TryAssignNextHerb();
        Assert.That(rejected.Success, Is.False);
        Assert.That(bath.Lineup.WaitingHerbs, Is.EqualTo(new[] { first, second }));
        Assert.That(rejected.Snapshot.WaitingCount, Is.EqualTo(2));

        Assert.That(bath.ReleaseHerb(occupant).Success);
        var updates = new List<FacilityStateSnapshot>();
        bath.StateChanged += updates.Add;
        var retry = bath.TryAssignNextHerb();

        Assert.That(retry.Success);
        Assert.That(bath.Occupancy.AssignedHerbs.Single(), Is.EqualTo(first));
        Assert.That(bath.Lineup.WaitingHerbs.Single(), Is.EqualTo(second));
        Assert.That(retry.Snapshot.WaitingCount, Is.EqualTo(1));
        Assert.That(updates, Is.EqualTo(new[] { retry.Snapshot }));
    }

    [Test]
    public void ExitClearsBothFacilitiesBeforeReportingClosureAndReentry()
    {
        var bath = CreateBath();
        var sauna = new SaunaFacility(2, "Sauna", 1, 1);
        var context = new AdditiveSceneContext("Bath_House");
        context.RegisterFacility(bath);
        context.RegisterFacility(sauna);
        var flow = new SceneFlowCoordinator();
        flow.RegisterContext(context);
        var entry = new SceneTransitionRequest(context.SceneName, default, "visit");

        Assert.That(flow.EnterScene(entry).Success);
        Assert.That(bath.TryAssignHerb(new("A", "warm")).Success);
        Assert.That(sauna.TryAssignHerb(new("B", "sauna")).Success);
        Assert.That(bath.EnqueueHerb(new("C", "warm")).Success);
        Assert.That(bath.Sessions.ActiveSessions, Has.Count.EqualTo(1));
        Assert.That(sauna.Sessions, Has.Count.EqualTo(1));

        int? bathAtClose = null, saunaAtClose = null;
        bath.StateChanged += s =>
        {
            if (s.Status == FacilityStatus.Closed) bathAtClose = bath.Sessions.ActiveSessions.Count;
        };
        sauna.StateChanged += s =>
        {
            if (s.Status == FacilityStatus.Closed) saunaAtClose = sauna.Sessions.Count;
        };
        Assert.That(flow.ExitCurrentScene("return to town").Success);
        Assert.That(flow.EnterScene(entry).Success);
        Assert.Multiple(() =>
        {
            Assert.That(bathAtClose, Is.Zero);
            Assert.That(saunaAtClose, Is.Zero);
            Assert.That(bath.Sessions.ActiveSessions, Is.Empty);
            Assert.That(sauna.Sessions, Is.Empty);
            Assert.That(bath.Occupancy.Count, Is.Zero);
            Assert.That(sauna.Occupancy.Count, Is.Zero);
            Assert.That(bath.Lineup.Count, Is.Zero);
            Assert.That(bath.CompleteBath("A"), Is.False);
        });
    }

    [TestCase(ElementalType.Fire, 0.45)]
    [TestCase(ElementalType.Water, 0.30)]
    public void SaunaPublishesOncePerPlacementAndIndependentHeatTick(ElementalType type, double gauge)
    {
        var sauna = new SaunaFacility(2, "Sauna", 1, 1);
        var updates = new List<FacilityStateSnapshot>();
        sauna.StateChanged += updates.Add;
        var actions = new ElementalActionController();
        var elemental = new ElementalAgent("E", type);
        Assert.That(actions.Capture(elemental));
        Assert.That(actions.AssignToFacility(elemental, sauna));
        Assert.That(updates, Has.Count.EqualTo(1));
        Assert.That(updates[0].Gauge, Is.EqualTo(gauge));
        Assert.That(updates[0].AssignedElementals, Is.EqualTo(1));

        Assert.That(sauna.TryAssignElemental(elemental), Is.False);
        Assert.That(updates, Has.Count.EqualTo(1));
        sauna.TickHeat(1);
        Assert.That(updates, Has.Count.EqualTo(2));
        Assert.That(updates[1].Gauge, Is.EqualTo(1));
    }
}
