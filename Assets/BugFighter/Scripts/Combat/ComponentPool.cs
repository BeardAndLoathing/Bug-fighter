using System;
using System.Collections.Generic;
using UnityEngine;

namespace BugFighter
{
    /// <summary>Pre-warmed pool of components. Nothing is instantiated or destroyed mid-fight.</summary>
    public sealed class ComponentPool<T> where T : Component
    {
        readonly Stack<T> idle;
        readonly Func<T> factory;

        public ComponentPool(Func<T> factory, int prewarm)
        {
            this.factory = factory;
            idle = new Stack<T>(Mathf.Max(prewarm, 4));
            for (int i = 0; i < prewarm; i++)
            {
                T item = factory();
                item.gameObject.SetActive(false);
                idle.Push(item);
            }
        }

        public T Get()
        {
            T item = idle.Count > 0 ? idle.Pop() : factory();
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            item.gameObject.SetActive(false);
            idle.Push(item);
        }
    }
}
