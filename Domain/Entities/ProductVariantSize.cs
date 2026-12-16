namespace Domain.Entities
{
    public class ProductVariantSize
    {
        public int ProductVariantId { get; set; }
        public virtual ProductVariant ProductVariant { get; set; } = null!;

        public int SizeId { get; set; }
        public virtual Size Size { get; set; } = null!;
    }
}
