using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public sealed class ContentCatalog<T> where T : IContentDefinition
	{
		private readonly ReadOnlyCollection<T> _items;
		private readonly Dictionary<ContentId, T> _byId;

		public ContentCatalog(IEnumerable<T> items)
		{
			if (items == null)
			{
				throw new ArgumentNullException(nameof(items));
			}

			List<T> catalogItems = new List<T>();
			_byId = new Dictionary<ContentId, T>();

			foreach (T item in items)
			{
				if (item == null)
				{
					throw new ArgumentException("Catalog contains a null definition", nameof(items));
				}

				if (!item.Id.IsValid)
				{
					throw new ArgumentException("Catalog contains a definition with an invalid id", nameof(items));
				}

				if (!_byId.TryAdd(item.Id, item))
				{
					throw new ArgumentException("Duplicate id " + item.Id.Value, nameof(items));
				}

				catalogItems.Add(item);
			}

			_items = catalogItems.AsReadOnly();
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
