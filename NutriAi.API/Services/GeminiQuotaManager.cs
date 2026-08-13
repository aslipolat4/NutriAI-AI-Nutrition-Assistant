using System.Collections.Concurrent;

namespace NutriAI.API.Services
{
    public class GeminiModelOption
    {
        public string Name { get; }
        public int RpmLimit { get; }
        public int RpdLimit { get; }

        public GeminiModelOption(string name, int rpmLimit, int rpdLimit)
        {
            Name = name;
            RpmLimit = rpmLimit;
            RpdLimit = rpdLimit;
        }
    }

    public class GeminiQuotaManager
    {
        private readonly ConcurrentDictionary<string, object> _locks = new();
        private readonly ConcurrentDictionary<string, Queue<DateTime>> _minuteWindow = new();
        private readonly ConcurrentDictionary<string, Queue<DateTime>> _dayWindow = new();
        private readonly ConcurrentDictionary<string, DateTime> _cooldownUntil = new();

        public static readonly List<GeminiModelOption> ModelChain = new()
        {
            new GeminiModelOption("gemini-3.6-flash", rpmLimit: 5, rpdLimit: 20),
            new GeminiModelOption("gemini-3.5-flash-lite", rpmLimit: 15, rpdLimit: 500),
            new GeminiModelOption("gemini-3.1-flash-lite", rpmLimit: 15, rpdLimit: 500),
        };

        private object GetLock(string model) =>
            _locks.GetOrAdd(model, _ => new object());

        public void SetCooldown(string modelName, TimeSpan duration)
        {
            _cooldownUntil[modelName] = DateTime.UtcNow.Add(duration);
        }

        private bool CanUse(GeminiModelOption model)
        {
            if (_cooldownUntil.TryGetValue(model.Name, out var until) && until > DateTime.UtcNow)
                return false;

            lock (GetLock(model.Name))
            {
                var now = DateTime.UtcNow;

                var minuteQueue = _minuteWindow.GetOrAdd(model.Name, _ => new Queue<DateTime>());
                while (minuteQueue.Count > 0 && (now - minuteQueue.Peek()).TotalSeconds > 60)
                    minuteQueue.Dequeue();

                var dayQueue = _dayWindow.GetOrAdd(model.Name, _ => new Queue<DateTime>());
                while (dayQueue.Count > 0 && (now - dayQueue.Peek()).TotalHours > 24)
                    dayQueue.Dequeue();

                return minuteQueue.Count < model.RpmLimit && dayQueue.Count < model.RpdLimit;
            }
        }

        private void RecordRequest(string modelName)
        {
            lock (GetLock(modelName))
            {
                var now = DateTime.UtcNow;
                _minuteWindow.GetOrAdd(modelName, _ => new Queue<DateTime>()).Enqueue(now);
                _dayWindow.GetOrAdd(modelName, _ => new Queue<DateTime>()).Enqueue(now);
            }
        }

        public GeminiModelOption? GetNextAvailableModel()
        {
            foreach (var model in ModelChain)
            {
                if (CanUse(model))
                    return model;
            }
            return null;
        }

        public void MarkUsed(string modelName) => RecordRequest(modelName);
    }
}