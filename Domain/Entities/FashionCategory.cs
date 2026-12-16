using System;
using System.Collections.Generic;

namespace Domain.Entities
{
    public class FashionCategory
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public int? ParentCategoryId { get; set; }
        public string? Icon { get; set; }
        public string? ImageUrl { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;
        public string? FilterConfigJson { get; set; }

        public virtual FashionCategory? ParentCategory { get; set; }
        public virtual ICollection<FashionCategory> Subcategories { get; set; } = new List<FashionCategory>();
        public virtual ICollection<StoreCategory> StoreCategories { get; set; } = new List<StoreCategory>();
    }
}
