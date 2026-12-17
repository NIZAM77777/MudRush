using System;
using MudRider.Core;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Bike
{

    /// <summary>Trigger collider on the rider's helmet. Forwards contacts to the crash controller.</summary>
    public class RiderHeadTrigger : MonoBehaviour
    {
        private BikeCrashController _crash;

        public void Configure(BikeCrashController crash)
        {
            _crash = crash;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_crash == null) return;
            _crash.ReportHeadContact(other, other.ClosestPoint(transform.position));
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_crash == null) return;
            _crash.ReportHeadContact(other, other.ClosestPoint(transform.position));
        }
    }
}
