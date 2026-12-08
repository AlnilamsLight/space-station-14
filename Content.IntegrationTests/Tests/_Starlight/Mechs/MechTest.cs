#nullable enable

using Content.IntegrationTests.Tests.Interaction;
using Content.Server._Starlight.Mechs;
using Content.Shared._Starlight.Mechs.Components;
using Content.Shared.Interaction.Components;
using Content.Shared.Vehicle.Systems;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Starlight.Mechs;

public sealed class MechTest : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman";

    [Test]
    public async Task PilotEntersCyclesEquipmentAndExits()
    {
        await SpawnTarget("MechRipleyFilled");
        var mech = STarget!.Value;
        await RunTicks(5);

        await Server.WaitAssertion(() =>
        {
            var clamp = SEntMan.SpawnAttachedTo("MechEquipmentClamp", SEntMan.GetComponent<TransformComponent>(mech).Coordinates);
            Assert.That(Server.System<MechSystem>().TryInsertEquipment((mech, SEntMan.GetComponent<MechComponent>(mech)), clamp), Is.True);

            var vehicle = Server.System<VehicleSystem>();
            Assert.That(vehicle.TryEnter(mech, SPlayer), Is.True);
        });

        await RunTicks(5);

        await Server.WaitAssertion(() =>
        {
            var vehicle = Server.System<VehicleSystem>();
            var mechSystem = Server.System<MechSystem>();
            var comp = SEntMan.GetComponent<MechComponent>(mech);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(vehicle.GetOperatorOrNull(mech), Is.EqualTo(SPlayer));
                Assert.That(SEntMan.GetComponent<MechPilotComponent>(SPlayer).Mech, Is.EqualTo(mech));
                Assert.That(SEntMan.GetComponent<InteractionRelayComponent>(SPlayer).RelayEntity, Is.EqualTo(mech));
                Assert.That(comp.Powered, Is.True);
                Assert.That(comp.EquipmentContainer.Count, Is.EqualTo(2));
                Assert.That(comp.SelectedEquipment, Is.EqualTo(comp.EquipmentContainer.ContainedEntities[0]));
            }

            mechSystem.CycleEquipment((mech, comp));
            Assert.That(comp.SelectedEquipment, Is.EqualTo(comp.EquipmentContainer.ContainedEntities[1]));
            mechSystem.CycleEquipment((mech, comp));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(comp.SelectedEquipment, Is.Null);

                Assert.That(vehicle.TryExit(mech), Is.True);
            }
        });

        await RunTicks(5);

        await Server.WaitAssertion(() =>
        {
            var vehicle = Server.System<VehicleSystem>();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(vehicle.HasOperator(mech), Is.False);
                Assert.That(SEntMan.HasComponent<MechPilotComponent>(SPlayer), Is.False);
                Assert.That(SEntMan.HasComponent<InteractionRelayComponent>(SPlayer), Is.False);
            }
        });
    }

    [Test]
    public async Task MechWithoutCellIsUnpowered()
    {
        await SpawnTarget("MechRipley");
        var mech = STarget!.Value;
        await RunTicks(30);

        await Server.WaitAssertion(() => Assert.That(SEntMan.GetComponent<MechComponent>(mech).Powered, Is.False));
    }
}
