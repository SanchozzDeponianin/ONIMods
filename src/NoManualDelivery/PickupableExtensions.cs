namespace NoManualDelivery
{
    internal static class PickupableExtensions
    {
        // разрешение подбирать вещи определяется второй галкой если она есть
        public static bool CouldBePickedUp(this Pickupable pickupable)
        {
            var storage = pickupable.storage;
            return storage == null || storage.automatable == null
                || (storage.automatable is Automatable2 automatable2 ? !automatable2.GetAutomationPikup() : !storage.automatable.GetAutomationOnly());
        }

        // может ли кусок быть зарезервирован
        public static bool CanBeHolded(this Pickupable pickupable)
        {
            return pickupable != null && (pickupable.storage == null
                || (pickupable.storage.automatable is Automatable2 automatable2 && automatable2.GetAutomationHoldPikup()));
        }

        public static bool TryGetHolder(this Pickupable pickupable, out AutomatableHolder holder)
        {
            if (Patches.PickupableHolder != null && pickupable != null && pickupable.fetchable_monitor != null)
            {
                holder = Patches.PickupableHolder.Get(pickupable.fetchable_monitor);
                if (holder == null)
                {
                    holder = new();
                    Patches.PickupableHolder.Set(holder, pickupable.fetchable_monitor);
                    // при первом обращении, а это скорее всего сразу после спавна
                    // если кусок в зоне досягаемости руки - зарезервируем ненадолго
                    if (pickupable.CanBeHolded() && TransferArmGroupProber.Get().IsReachable(pickupable.cachedCell))
                        holder.SetShortTimeout();
                }
                return true;
            }
            else
            {
                holder = null;
                return false;
            }
        }
    }
}
