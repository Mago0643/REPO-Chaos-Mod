using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Lego.ChaosMod.Backend;

// i wanted to make this as util that everybody can use, so here it is.

/// <summary>
/// The system generates pseudo-random values according to the following logic:  <para>
/// 1. Checks if the newly generated item exists within a list of maximum size <c>n</c>.  </para>
/// 2. If the item already exists in the list, it re-picks a new value. <para>
/// 3. If it is not present, it appends the item to the list and returns it. </para>
/// 4. To simulate true randomness, there is an <c>N%</c> probability that it skips the duplication check and directly returns the value.
/// </summary>
public class RandomSystem<T> {
    /// <summary>
    /// The full pool of items to pick from. <para>
    /// Assigning a new list copies it and clamps <see cref="maxItemSize"/> to the new list's size. </para>
    /// </summary>
    public IReadOnlyList<T> Items {
        get => _items.AsReadOnly();
        set {
            _items = value.ToList();
            _maxItemSize = Mathf.Clamp(_maxItemSize, 0, _items.Count);
            Reset();
        }
    }

    /// <summary>
    /// The number of recent results remembered for duplicate avoidance. <para>
    /// Automatically clamped to the range [0, number of items]. </para>
    /// </summary>
    public int maxItemSize {
        get => _maxItemSize;
        set => _maxItemSize = Mathf.Clamp(value, 0, _items.Count);
    }

    /// <summary>
    /// The probability (0.0 to 1.0) that the duplicate check is skipped and a value is returned as-is.
    /// Out-of-range values are clamped. Defaults to 0.25 (25%)
    /// </summary>
    public double randomChance {
        get => _randomChance;
        set => _randomChance = Math.Min(Math.Max(value, 0), 1);
    }
    
    private List<T> _items;
    private List<int> _results = new();
    private int _maxItemSize = 10;
    private double _randomChance = .25;
    private System.Random rnd;

    /// <summary>
    /// Creates a new <see cref="RandomSystem{T}"/>.
    /// </summary>
    /// <param name="items">The pool of items to pick from.</param>
    /// <param name="maxItemSize">How many recent results to remember when avoiding duplicates.</param>
    /// <param name="randomChance">
    /// The probability (0.0 to 1.0) of skipping the duplicate check. Defaults to 0.25.
    /// </param>
    public RandomSystem(List<T> items, int maxItemSize, double randomChance = 0.25) {
        _items = items;
        this.maxItemSize = maxItemSize;
        this.randomChance = randomChance;

        rnd = new System.Random();
    }

    /// <summary>
    /// Returns a random item that is not among the most recent results.
    /// With probability <see cref="randomChance"/>, the duplicate check is skipped
    /// and the item may repeat a recent result.
    /// </summary>
    /// <returns>
    /// The picked item, or <c>default</c> if the item pool is empty
    /// (an error is logged in that case).
    /// </returns>
    public T? GetValue() {
        int idx = GetValueAsInt();
        return idx == -1 ? default : _items[idx];
    }

    /// <summary>
    /// <see cref="GetValue"/>, but It returns List's index.
    /// </summary>
    /// <returns>Item index</returns>
    public int GetValueAsInt() {
        if (_items.Count == 0) {
            Logging.Error("Item list is empty.");
            return -1;
        }

        if (_maxItemSize > 0 && _results.Count >= _maxItemSize)
            _results.RemoveRange(0, _results.Count - _maxItemSize + 1);

        int index = -1;
        int loop = 0;
        while (true) {
            loop++;
            if (loop >= 1000) {
                Logging.Error("Random pick failed: Loop reached over 1000!");
                break;
            }

            index = rnd.Next(_items.Count);
            if (!_results.Contains(index) || rnd.NextDouble() <= randomChance) break;
        }

        if (_maxItemSize > 0) _results.Add(index);
        return index;
    }

    /// <summary>
    /// Removes last history of recent results.
    /// </summary>
    public int CancelLastPick()
    {
        if (_results.Count > 0) {
            int val = _results[0];
            _results.RemoveAt(0);
            return val;
        }
        return -1;
    }

    /// <summary>
    /// Clears the history of recent results, so every item is eligible again.
    /// </summary>
    public void Reset() {
        _results.Clear();
    }
}