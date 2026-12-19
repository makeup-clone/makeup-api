using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Models.Products;

public class ProductFilterModel
{
    public long? CategoryId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 15;
}