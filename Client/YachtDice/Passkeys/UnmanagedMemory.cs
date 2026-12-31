using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace YachtDice.Passkeys
{
    /// <summary>
    /// Keeps the unmanaged memory that a call to Windows needs and frees all of it when the call ends.
    /// </summary>
    internal sealed class UnmanagedMemory : IDisposable
    {
        private const int MinimumBlockSize = 1;
        private const int FirstByteIndex = 0;

        private readonly List<IntPtr> _blocks = new List<IntPtr>();

        /// <summary>
        /// Copies the bytes to unmanaged memory.
        /// </summary>
        /// <param name="bytesToCopy">Bytes to copy.</param>
        /// <returns>Pointer to the copy.</returns>
        public IntPtr CopyBytes(byte[] bytesToCopy)
        {
            IntPtr block = Marshal.AllocHGlobal(Math.Max(bytesToCopy.Length, MinimumBlockSize));

            Marshal.Copy(bytesToCopy, FirstByteIndex, block, bytesToCopy.Length);
            _blocks.Add(block);

            return block;
        }

        /// <summary>
        /// Copies the text to unmanaged memory as UTF-16 with a terminator.
        /// </summary>
        /// <param name="text">Text to copy.</param>
        /// <returns>Pointer to the copy.</returns>
        public IntPtr CopyText(string text)
        {
            IntPtr block = Marshal.StringToHGlobalUni(text);

            _blocks.Add(block);

            return block;
        }

        /// <summary>
        /// Copies the items to unmanaged memory, one after the other, as the array of structures that Windows reads.
        /// </summary>
        /// <typeparam name="TStructure">Type of the structure.</typeparam>
        /// <param name="items">Items to copy.</param>
        /// <returns>Pointer to the first item.</returns>
        public IntPtr CopyStructures<TStructure>(IList<TStructure> items)
            where TStructure : struct
        {
            int itemSize = Marshal.SizeOf(typeof(TStructure));
            IntPtr block = Marshal.AllocHGlobal(Math.Max(itemSize * items.Count, MinimumBlockSize));

            _blocks.Add(block);

            for (int itemIndex = 0; itemIndex < items.Count; itemIndex++)
            {
                Marshal.StructureToPtr(items[itemIndex], new IntPtr(block.ToInt64() + (itemIndex * itemSize)), false);
            }

            return block;
        }

        /// <summary>
        /// Frees all the memory that was reserved.
        /// </summary>
        public void Dispose()
        {
            foreach (IntPtr block in _blocks)
            {
                Marshal.FreeHGlobal(block);
            }

            _blocks.Clear();
        }
    }
}
