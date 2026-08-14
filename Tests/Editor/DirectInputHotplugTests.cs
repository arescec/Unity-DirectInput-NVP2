using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;

namespace DirectInputManager.Editor.Tests
{
    [TestFixture]
    [Category("NWH")]
    [Category("DirectInput")]
    [Category("EditMode")]
    public class DirectInputHotplugTests
    {
        [Test]
        public void ScanCoordinator_CoalescesOverlappingRequestsIntoOneFollowUp()
        {
            var coordinator = new DeviceChangeScanCoordinator();
            int generation = coordinator.Activate();

            Assert.That(coordinator.TryCaptureActiveGeneration(out int capturedGeneration), Is.True);
            Assert.That(capturedGeneration, Is.EqualTo(generation));
            Assert.That(coordinator.TryStartOrCoalesce(generation), Is.True,
                "The first request must start a scan.");
            Assert.That(coordinator.TryStartOrCoalesce(generation), Is.False,
                "A request during enumeration must be coalesced.");
            Assert.That(coordinator.TryStartOrCoalesce(generation), Is.False,
                "Any number of overlapping requests must remain one follow-up scan.");
            Assert.That(coordinator.TryConsumeRescan(generation), Is.True);
            Assert.That(coordinator.TryConsumeRescan(generation), Is.False,
                "The coalesced request must be consumed only once.");
            Assert.That(coordinator.CompleteAndRestartIfNeeded(generation), Is.False);
        }

        [Test]
        public void ScanCoordinator_PromotesRequestArrivingAtCompletionWithoutOverlap()
        {
            var coordinator = new DeviceChangeScanCoordinator();
            int generation = coordinator.Activate();

            Assert.That(coordinator.TryStartOrCoalesce(generation), Is.True);
            Assert.That(coordinator.TryStartOrCoalesce(generation), Is.False);
            Assert.That(coordinator.CompleteAndRestartIfNeeded(generation), Is.True,
                "A request racing with completion must atomically become the next scan.");
            Assert.That(coordinator.CompleteAndRestartIfNeeded(generation), Is.False);
        }

        [Test]
        public void ScanCoordinator_DeactivateInvalidatesQueuedAndRunningWork()
        {
            var coordinator = new DeviceChangeScanCoordinator();
            int stoppedGeneration = coordinator.Activate();
            Assert.That(coordinator.TryStartOrCoalesce(stoppedGeneration), Is.True);

            coordinator.Deactivate();

            Assert.That(coordinator.IsActive(stoppedGeneration), Is.False);
            Assert.That(coordinator.TryStartOrCoalesce(stoppedGeneration), Is.False);
            Assert.That(coordinator.TryConsumeRescan(stoppedGeneration), Is.False);
            Assert.That(coordinator.CompleteAndRestartIfNeeded(stoppedGeneration), Is.False);

            int restartedGeneration = coordinator.Activate();
            Assert.That(restartedGeneration, Is.Not.EqualTo(stoppedGeneration));
            Assert.That(coordinator.TryStartOrCoalesce(stoppedGeneration), Is.False,
                "A stale callback from before StopDirectInput must remain invalid after restart.");
            Assert.That(coordinator.TryStartOrCoalesce(restartedGeneration), Is.True);
        }

        [Test]
        public void ManagedStopReset_ClearsDeviceStateAndQuarantinesOldWriterLease()
        {
            const string guid = "managed-stop-reset-test-guid";
            var device = new DeviceInfo
            {
                guidInstance = guid,
                productName = "Managed stop reset test device"
            };
            var writerCounts = new Dictionary<string, int> { [guid] = 2 };
            var retiredWriterGuids = new HashSet<string>();
            var deferredEffectStops = new HashSet<string> { guid };
            var deferredDeviceDestroys = new HashSet<string> { guid };
            var activeDevices = new Dictionary<string, ActiveDeviceInfo>
            {
                [guid] = new ActiveDeviceInfo { deviceInfo = device }
            };
            DeviceInfo[] devices = { device };

            DIManager.ResetManagedCollectionsAfterStop(
                writerCounts,
                retiredWriterGuids,
                deferredEffectStops,
                deferredDeviceDestroys,
                activeDevices,
                out devices);

            Assert.That(devices, Is.Empty,
                "A stopped native session must not leave an enumerable device snapshot.");
            Assert.That(activeDevices, Is.Empty,
                "Native Stop destroys every attachment, so the managed attachment cache must be cleared.");
            Assert.That(deferredEffectStops, Is.Empty);
            Assert.That(deferredDeviceDestroys, Is.Empty,
                "Deferred teardown from the old session must not run against a restarted device.");
            Assert.That(writerCounts[guid], Is.EqualTo(2),
                "Every pre-stop writer stays recorded until its original lease is released.");
            Assert.That(retiredWriterGuids, Does.Contain(guid));
            Assert.That(DIManager.CanAcquireExternalFfbWriterLease(
                    true, guid, retiredWriterGuids, deferredEffectStops, deferredDeviceDestroys),
                Is.False,
                "A restarted session must not grant a competing lease while the old writer can still run.");

            DIManager.ReleaseExternalFfbWriterLease(writerCounts, retiredWriterGuids, guid);

            Assert.That(writerCounts[guid], Is.EqualTo(1));
            Assert.That(retiredWriterGuids, Does.Contain(guid));
            Assert.That(DIManager.CanAcquireExternalFfbWriterLease(
                    true, guid, retiredWriterGuids, deferredEffectStops, deferredDeviceDestroys),
                Is.False,
                "The GUID stays quarantined until the final pre-stop lease is released.");

            DIManager.ReleaseExternalFfbWriterLease(writerCounts, retiredWriterGuids, guid);

            Assert.That(writerCounts, Is.Empty);
            Assert.That(retiredWriterGuids, Does.Not.Contain(guid));
            Assert.That(DIManager.CanAcquireExternalFfbWriterLease(
                    true, guid, retiredWriterGuids, deferredEffectStops, deferredDeviceDestroys),
                Is.True,
                "The GUID becomes available after the final pre-stop lease is released.");
            Assert.That(DIManager.CanAcquireExternalFfbWriterLease(
                    false, guid, retiredWriterGuids, deferredEffectStops, deferredDeviceDestroys),
                Is.False,
                "A stopped session must not grant new writer leases.");
        }

        [Test]
        public void Debouncer_CancelPreventsPendingCallback()
        {
            var debouncer = new Debouncer(20);
            int callbackCount = 0;

            debouncer.Debounce(() => Interlocked.Increment(ref callbackCount));
            debouncer.Cancel();
            Thread.Sleep(100);

            Assert.That(callbackCount, Is.Zero);
        }

        [Test]
        public void EditorInitializationPolicy_SkipsBatchModeOnly()
        {
            Assert.That(global::DirectInputEditorInitializationPolicy.ShouldAutoInitialize(true), Is.False,
                "Batch-mode import/build validation must not initialize or attach DirectInput devices.");
            Assert.That(global::DirectInputEditorInitializationPolicy.ShouldAutoInitialize(false), Is.True,
                "Interactive editor auto-initialization must remain unchanged.");
        }
    }
}
