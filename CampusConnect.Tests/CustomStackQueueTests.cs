using CampusConnect.DataStructures;
using Xunit;

namespace CampusConnect.Tests;

public sealed class CustomStackQueueTests
{
    [Fact]
    public void Stack_IsLifoAndGrows()
    {
        CustomStack<int> stack = new(initialCapacity: 2);

        for (int i = 1; i <= 10; i++)
        {
            stack.Push(i);
        }

        Assert.Equal(10, stack.Count);
        Assert.Equal(10, stack.Peek());

        for (int i = 10; i >= 1; i--)
        {
            Assert.Equal(i, stack.Pop());
        }

        Assert.True(stack.IsEmpty);
    }

    [Fact]
    public void Stack_EmptyOperationsThrow()
    {
        CustomStack<int> stack = new();

        Assert.Throws<InvalidOperationException>(() => stack.Pop());
        Assert.Throws<InvalidOperationException>(() => stack.Peek());

        stack.Push(1);
        stack.Clear();

        Assert.True(stack.IsEmpty);
        Assert.Throws<InvalidOperationException>(() => stack.Pop());
    }

    [Fact]
    public void Queue_IsFifoAndWrapsAround()
    {
        CustomQueue<int> queue = new(initialCapacity: 4);

        queue.Enqueue(1);
        queue.Enqueue(2);
        queue.Enqueue(3);
        queue.Enqueue(4);

        Assert.Equal(1, queue.Dequeue());
        Assert.Equal(2, queue.Dequeue());

        queue.Enqueue(5);
        queue.Enqueue(6);

        Assert.Equal(new[] { 3, 4, 5, 6 }, Drain(queue));
    }

    [Fact]
    public void Queue_GrowsAndPreservesOrder()
    {
        CustomQueue<int> queue = new(initialCapacity: 2);

        for (int i = 1; i <= 10; i++)
        {
            queue.Enqueue(i);
        }

        Assert.Equal(10, queue.Count);
        Assert.Equal(1, queue.Peek());
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, Drain(queue));
    }

    [Fact]
    public void Queue_EmptyOperationsThrowAndClearWorks()
    {
        CustomQueue<int> queue = new();

        Assert.Throws<InvalidOperationException>(() => queue.Dequeue());
        Assert.Throws<InvalidOperationException>(() => queue.Peek());

        queue.Enqueue(1);
        queue.Enqueue(2);
        queue.Clear();

        Assert.True(queue.IsEmpty);
        Assert.Equal(0, queue.Count);
        Assert.Throws<InvalidOperationException>(() => queue.Dequeue());
    }

    private static int[] Drain(CustomQueue<int> queue)
    {
        int count = queue.Count;
        int[] values = new int[count];

        for (int i = 0; i < count; i++)
        {
            values[i] = queue.Dequeue();
        }

        return values;
    }
}
