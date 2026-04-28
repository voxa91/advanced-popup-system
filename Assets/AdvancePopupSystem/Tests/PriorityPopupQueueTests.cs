using NUnit.Framework;

namespace Popups.Tests
{
    public sealed class PriorityPopupQueueTests
    {
        private sealed class Req : IPopupRequest
        {
            public int Priority { get; }
            public PopupDisplayMode DisplayMode { get; } = PopupDisplayMode.Regular;
            public string Tag { get; }
            public Req(string tag, int priority) { Tag = tag; Priority = priority; }
            public override string ToString() => $"{Tag}@{Priority}";
        }

        // ── Helpers ────────────────────────────────────────────────

        private static string DequeueAny(PriorityPopupQueue<Req> q)
        {
            Assert.IsTrue(q.TryDequeue(_ => true, out var head), "queue should not be empty");
            return head.Tag;
        }

        // ── TryDequeue ─────────────────────────────────────────────

        [Test]
        public void HigherPriority_DequeuedFirst()
        {
            var q = new PriorityPopupQueue<Req>();
            q.Enqueue(new Req("a", 5));
            q.Enqueue(new Req("b", 10));
            q.Enqueue(new Req("c", 3));

            Assert.AreEqual("b", DequeueAny(q));
        }

        [Test]
        public void EqualPriority_DequeuesInFifoOrder()
        {
            var q = new PriorityPopupQueue<Req>();
            q.Enqueue(new Req("first", 5));
            q.Enqueue(new Req("second", 5));
            q.Enqueue(new Req("third", 5));

            Assert.AreEqual("first", DequeueAny(q));
            Assert.AreEqual("second", DequeueAny(q));
            Assert.AreEqual("third", DequeueAny(q));
        }

        [Test]
        public void Mixed_HighestPriorityWinsThenFifo()
        {
            var q = new PriorityPopupQueue<Req>();
            q.Enqueue(new Req("low1", 1));
            q.Enqueue(new Req("high1", 10));
            q.Enqueue(new Req("low2", 1));
            q.Enqueue(new Req("high2", 10));
            q.Enqueue(new Req("mid", 5));

            Assert.AreEqual("high1", DequeueAny(q));
            Assert.AreEqual("high2", DequeueAny(q));
            Assert.AreEqual("mid",   DequeueAny(q));
            Assert.AreEqual("low1",  DequeueAny(q));
            Assert.AreEqual("low2",  DequeueAny(q));
        }

        [Test]
        public void EmptyQueue_TryDequeueReturnsFalse()
        {
            var q = new PriorityPopupQueue<Req>();
            Assert.IsFalse(q.TryDequeue(_ => true, out var removed));
            Assert.IsNull(removed);
        }

        [Test]
        public void TryDequeue_PredicateSelectsFirstMatchInPriorityOrder()
        {
            var q = new PriorityPopupQueue<Req>();
            q.Enqueue(new Req("low", 1));
            q.Enqueue(new Req("hi-a", 10));
            q.Enqueue(new Req("mid", 5));
            q.Enqueue(new Req("hi-b", 10));

            Assert.IsTrue(q.TryDequeue(r => r.Priority == 10, out var first));
            Assert.AreEqual("hi-a", first.Tag);

            Assert.IsTrue(q.TryDequeue(r => r.Priority == 10, out var second));
            Assert.AreEqual("hi-b", second.Tag);

            Assert.IsFalse(q.TryDequeue(r => r.Priority == 10, out _));
        }

        [Test]
        public void TryDequeue_NoMatch_LeavesQueueIntact()
        {
            var q = new PriorityPopupQueue<Req>();
            q.Enqueue(new Req("a", 1));
            q.Enqueue(new Req("b", 2));

            Assert.IsFalse(q.TryDequeue(r => r.Priority > 100, out _));

            Assert.AreEqual("b", DequeueAny(q));
            Assert.AreEqual("a", DequeueAny(q));
        }

        // ── Remove ─────────────────────────────────────────────────

        [Test]
        public void Remove_ByReference_PullsItemOut()
        {
            var q = new PriorityPopupQueue<Req>();
            var a = new Req("a", 5);
            var b = new Req("b", 10);
            var c = new Req("c", 3);
            q.Enqueue(a);
            q.Enqueue(b);
            q.Enqueue(c);

            Assert.IsTrue(q.Remove(b));

            // b is gone — dequeue order is now a (prio 5), c (prio 3).
            Assert.AreEqual("a", DequeueAny(q));
            Assert.AreEqual("c", DequeueAny(q));
        }

        [Test]
        public void Remove_NotInQueue_ReturnsFalse()
        {
            var q = new PriorityPopupQueue<Req>();
            q.Enqueue(new Req("a", 5));

            Assert.IsFalse(q.Remove(new Req("ghost", 5)));
            Assert.AreEqual("a", DequeueAny(q));
        }

        [Test]
        public void Remove_FromEmptyQueue_ReturnsFalse()
        {
            var q = new PriorityPopupQueue<Req>();
            Assert.IsFalse(q.Remove(new Req("anything", 1)));
        }
    }
}
