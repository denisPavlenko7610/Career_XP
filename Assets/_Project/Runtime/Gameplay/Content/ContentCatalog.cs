using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class ContentCatalog<T> where T : IContentDefinition
	{
		private readonly List<T> _items;
		private readonly Dictionary<ContentId, T> _byId;

		public ContentCatalog(IEnumerable<T> items)
		{
			if (items == null)
			{
				throw new ArgumentNullException(nameof(items));
			}

			_items = new List<T>();
			_byId = new Dictionary<ContentId, T>();

			foreach (T item in items)
			{
				if (item == null)
				{
					throw new ArgumentException("Catalog contains a null definition", nameof(items));
				}

				if (!_byId.TryAdd(item.Id, item))
				{
					throw new ArgumentException("Duplicate id " + item.Id.Value, nameof(items));
				}

				_items.Add(item);
			}
		}

		public int Count
		{
			get { return _items.Count; }
		}

		public IReadOnlyList<T> All
		{
			get { return _items; }
		}

		public bool Contains(ContentId id)
		{
			return _byId.ContainsKey(id);
		}

		public bool TryGet(ContentId id, out T definition)
		{
			return _byId.TryGetValue(id, out definition);
		}

		public T Get(ContentId id)
		{
			if (!_byId.TryGetValue(id, out T definition))
			{
				throw new KeyNotFoundException("Unknown id " + id.Value);
			}

			return definition;
		}
	}
}
