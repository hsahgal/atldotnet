using System;
using System.Buffers;

namespace ATL;

/// <summary>
/// Encapulates the renting and releasing memory from ArrayPool.
/// Be sure to declare the variable with 'using' or use a try/finally block to call Dispose.
/// </summary>
/// <typeparam name="T">The type of array to allocate</typeparam>
internal ref struct RentedBlock<T>
{
    private const int MINIMUM_SIZE = 512;
    // private const uint HI_MASK = (0xFFFFFFFF - MINIMUM_SIZE) + 1;
    // private const uint LO_MASK = MINIMUM_SIZE - 1;

    /// <summary>
    /// A large block size - 84K.
    /// </summary>
    public const int LARGE_BLOCK_SIZE = 84 * 1024;

    public const int MAX_BLOCK_SIZE_32 = 2 << 30;

    private readonly T[] _data;
    private bool _disposed = false;

    /// <summary>
    /// The size requested for allocation.
    /// </summary>
    public int Size { get; }

    /// <summary>
    /// Allocates an instance of RentedBlock with a backing array from the shared ArrayPool
    /// </summary>
    /// <param name="size">Size of the block to allocate</param>
    /// <exception cref="ArgumentOutOfRangeException">If the size is less than 1</exception>
    public RentedBlock(int size)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1, nameof(size));

        Size = size;
        size = Math.Max(size, MINIMUM_SIZE);
        _data = ArrayPool<T>.Shared.Rent(size);
    }

    /// <summary>
    /// Returns the allocated memory to the shared ArrayPool
    /// </summary>
    public void Dispose()
    {
        _disposed = true;
        ArrayPool<T>.Shared.Return(_data);
    }

    /// <summary>
    /// Returns the allocated memory as a Span
    /// </summary>
    public Span<T> AsSpan()
    {
        ObjectDisposedException.ThrowIf(_disposed, typeof(RentedBlock<>));
        return _data.AsSpan(0, Size);
    }

    /// <summary>
    /// Returns a slice of the allocated memory as a Span
    /// </summary>
    public Span<T> AsSpan(int start, int length)
    {
        ObjectDisposedException.ThrowIf(_disposed, typeof(RentedBlock<>));

        length = Math.Min(length, Size);
        return _data.AsSpan(start, length);
    }

    /// <summary>
    /// Implicitly converts the RentedBlock memory into a Span
    /// </summary>
    /// <param name="block">The block whose memory to expose</param>
    /// <returns></returns>
    /// <exception cref="ObjectDisposedException"></exception>
    public static implicit operator Span<T>(RentedBlock<T> block)
        => block._disposed ? throw new ObjectDisposedException(nameof(RentedBlock<>)) : block.AsSpan();
}