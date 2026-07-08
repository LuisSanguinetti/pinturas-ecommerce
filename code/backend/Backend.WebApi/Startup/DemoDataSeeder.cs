using Backend.BusinessLogic.Auth;
using Backend.DataAccess.Context;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Backend.WebApi.Startup;

// Development-only demo dataset. Fills EVERY domain object so a fresh dev database
// exercises the whole system end to end:
//   Brands · Categories (incl. a parent → child hierarchy) · Products · Variants ·
//   Inventory (incl. an out-of-stock variant) · Promotions (active + expired) ·
//   a Customer with an active Cart · an anonymous Cart · a completed Order with
//   OrderItems + Payment + Invoice · a few AuditLog entries.
//
// Idempotent: does nothing once any Brand exists (so it seeds exactly once and never
// touches a database that already has catalog data). Never runs outside Development
// — wired that way in DbInitializer. Image URLs point at picsum.photos purely so the
// storefront shows real images; they are plain strings, swap for any URL.
public static class DemoDataSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasherService hasher)
    {
        if (await db.Brands.AnyAsync())
        {
            return; // already seeded, or real data present — leave it alone
        }

        var casa = await db.Sections.FirstAsync(s => s.Slug == "casa");
        var automotriz = await db.Sections.FirstAsync(s => s.Slug == "automotriz");
        var now = DateTime.UtcNow;

        // Demo product images: labeled colour swatches (placehold.co) — controlled and
        // clearly on-topic for a paint store, unlike random keyword stock-photo services
        // (which return any community photo tagged with the word). Swap ImageUrl for real
        // product photo URLs when they exist.
        static string Swatch(string bgHex, string label) =>
            $"https://placehold.co/800x800/{bgHex}/ffffff/png?text={Uri.EscapeDataString(label)}";

        // --- Brands ---
        Brand NewBrand(string name) => new() { Id = Guid.NewGuid(), Name = name };
        var inca = NewBrand("Inca");
        var tersuave = NewBrand("Tersuave");
        var sinteplast = NewBrand("Sinteplast");
        var sherwin = NewBrand("Sherwin-Williams");
        var colorin = NewBrand("Colorín");
        db.Brands.AddRange(inca, tersuave, sinteplast, sherwin, colorin);

        // --- Categories (Látex is a parent with two children, to show the hierarchy) ---
        Category NewCategory(string name, string slug, Section section, Category? parent = null) => new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Slug = slug,
            SectionId = section.Id,
            ParentCategoryId = parent?.Id,
        };
        var latex = NewCategory("Látex", "latex", casa);
        var latexInterior = NewCategory("Látex Interior", "latex-interior", casa, latex);
        var latexExterior = NewCategory("Látex Exterior", "latex-exterior", casa, latex);
        var impermeabilizantes = NewCategory("Impermeabilizantes", "impermeabilizantes", casa);
        var esmaltes = NewCategory("Esmaltes Sintéticos", "esmaltes-sinteticos", casa);
        var lacas = NewCategory("Lacas", "lacas", automotriz);
        var barnices = NewCategory("Barnices", "barnices", automotriz);
        var aerosoles = NewCategory("Aerosoles", "aerosoles", automotriz);
        db.Categories.AddRange(
            latex, latexInterior, latexExterior, impermeabilizantes, esmaltes, lacas, barnices, aerosoles);

        // --- Products + Variants + Inventory ---
        Product NewProduct(string code, string name, string description, Section section, Category category,
            Brand brand, decimal basePrice, string imageBg, string imageLabel, decimal iva = 0.22m, decimal imesi = 0m)
        {
            var product = new Product
            {
                Id = Guid.NewGuid(),
                Code = code,
                Name = name,
                Description = description,
                SectionId = section.Id,
                CategoryId = category.Id,
                BrandId = brand.Id,
                BasePrice = basePrice,
                IvaRate = iva,
                ImesiRate = imesi,
                ImageUrl = Swatch(imageBg, imageLabel),
            };
            db.Products.Add(product);
            return product;
        }

        Variant NewVariant(Product product, string sku, string color, decimal liters, int stock,
            decimal? priceOverride = null)
        {
            var variant = new Variant
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                Sku = sku,
                Color = color,
                SizeLiters = liters,
                PriceOverride = priceOverride,
            };
            db.Variants.Add(variant);
            db.Inventories.Add(new Inventory
            {
                Id = Guid.NewGuid(),
                VariantId = variant.Id,
                QuantityOnHand = stock,
                QuantityReserved = 0,
            });
            return variant;
        }

        // Casa
        var latexInt = NewProduct("PIN-1001", "Látex Interior Lavable",
            "Pintura al agua para interiores, lavable y de secado rápido.",
            casa, latexInterior, inca, 890m, "2563eb", "Latex Interior");
        var latexIntBlanco4 = NewVariant(latexInt, "LATINT-BLA-4", "Blanco", 4m, 40);
        NewVariant(latexInt, "LATINT-BLA-20", "Blanco", 20m, 15);
        NewVariant(latexInt, "LATINT-BEI-4", "Beige", 4m, 25);

        var latexExt = NewProduct("PIN-1002", "Látex Exterior Frentes",
            "Pintura acrílica para exteriores, resistente a la intemperie y los rayos UV.",
            casa, latexExterior, tersuave, 1290m, "0ea5e9", "Latex Exterior");
        var latexExtBlanco4 = NewVariant(latexExt, "LATEXT-BLA-4", "Blanco", 4m, 30);
        NewVariant(latexExt, "LATEXT-BLA-20", "Blanco", 20m, 8);

        var membrana = NewProduct("PIN-1003", "Membrana Impermeabilizante",
            "Membrana líquida para impermeabilizar techos y terrazas.",
            casa, impermeabilizantes, sinteplast, 2150m, "b91c1c", "Membrana");
        NewVariant(membrana, "MEMB-BLA-20", "Blanco", 20m, 12);
        NewVariant(membrana, "MEMB-ROJ-20", "Rojo", 20m, 0); // out of stock — exercises the "sin stock" path

        var esmalte = NewProduct("PIN-1004", "Esmalte Sintético Brillante",
            "Esmalte para madera y metal, terminación brillante de alta cobertura.",
            casa, esmaltes, colorin, 640m, "111827", "Esmalte");
        var esmalteNegro1 = NewVariant(esmalte, "ESM-NEG-1", "Negro", 1m, 50);
        NewVariant(esmalte, "ESM-BLA-1", "Blanco", 1m, 45);
        NewVariant(esmalte, "ESM-AZU-1", "Azul", 1m, 20, priceOverride: 690m); // per-variant price override

        var enduido = NewProduct("PIN-1005", "Enduido Plástico Interior",
            "Enduido para nivelar y reparar paredes interiores antes de pintar.",
            casa, latexInterior, inca, 520m, "6b7280", "Enduido");
        NewVariant(enduido, "END-4", "Blanco", 4m, 35);
        NewVariant(enduido, "END-20", "Blanco", 20m, 10);

        // Automotriz
        var laca = NewProduct("AUT-2001", "Laca Poliuretánica Automotriz",
            "Laca de alta resistencia y brillo para repintado automotor.",
            automotriz, lacas, sherwin, 1780m, "1f2937", "Laca Automotriz");
        NewVariant(laca, "LACA-NEG-1", "Negro", 1m, 18);
        NewVariant(laca, "LACA-ROJ-1", "Rojo", 1m, 12);

        var barniz = NewProduct("AUT-2002", "Barniz Transparente 2K",
            "Barniz bicomponente de alto brillo para acabado automotor.",
            automotriz, barnices, sherwin, 1990m, "065f46", "Barniz 2K");
        var barnizTrans1 = NewVariant(barniz, "BAR-TRA-1", "Transparente", 1m, 22);
        NewVariant(barniz, "BAR-TRA-4", "Transparente", 4m, 9);

        var aerosol = NewProduct("AUT-2003", "Aerosol de Retoque",
            "Aerosol para retoques rápidos de pintura y detalles.",
            automotriz, aerosoles, tersuave, 420m, "7c3aed", "Aerosol");
        NewVariant(aerosol, "AER-NEG", "Negro", 0.4m, 60);
        NewVariant(aerosol, "AER-PLA", "Plata", 0.4m, 0); // out of stock
        NewVariant(aerosol, "AER-BLA", "Blanco", 0.4m, 40);

        var convertidor = NewProduct("AUT-2004", "Convertidor de Óxido",
            "Convierte el óxido y protege la superficie metálica antes de pintar.",
            automotriz, lacas, sinteplast, 760m, "92400e", "Convertidor");
        NewVariant(convertidor, "CONV-1", "Transparente", 1m, 33);
        NewVariant(convertidor, "CONV-4", "Transparente", 4m, 14);

        // --- Promotions (two active, one expired — shows the best-active-at-checkout rule) ---
        db.Promotions.AddRange(
            new Promotion
            {
                Id = Guid.NewGuid(),
                Name = "Descuento Otoño",
                DiscountType = DiscountType.Percentage,
                Value = 10m,
                StartsAt = now.AddDays(-10),
                EndsAt = now.AddDays(20),
            },
            new Promotion
            {
                Id = Guid.NewGuid(),
                Name = "Ahorro en Impermeabilizantes",
                DiscountType = DiscountType.Fixed,
                Value = 300m,
                StartsAt = now.AddDays(-5),
                EndsAt = now.AddDays(30),
            },
            new Promotion
            {
                Id = Guid.NewGuid(),
                Name = "Liquidación de Verano",
                DiscountType = DiscountType.Percentage,
                Value = 15m,
                StartsAt = now.AddDays(-120),
                EndsAt = now.AddDays(-30), // expired — should NOT apply
            });

        // --- Customer (non-admin) with an active cart ---
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            Email = "cliente@demo.uy",
            FullName = "María González",
            Role = CustomerRole.Customer,
            PasswordHash = string.Empty,
        };
        customer.PasswordHash = hasher.Hash(customer, "Demo1234!");
        db.Customers.Add(customer);

        var customerCart = new Cart
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            SessionToken = Guid.NewGuid(),
            CreatedAt = now,
        };
        db.Carts.Add(customerCart);
        db.CartItems.Add(new CartItem
        {
            Id = Guid.NewGuid(),
            CartId = customerCart.Id,
            VariantId = latexExtBlanco4.Id,
            Quantity = 2,
        });

        // --- Anonymous cart (session-only, exercises the anonymous path + purge job) ---
        var anonymousCart = new Cart
        {
            Id = Guid.NewGuid(),
            CustomerId = null,
            SessionToken = Guid.NewGuid(),
            CreatedAt = now.AddDays(-1),
        };
        db.Carts.Add(anonymousCart);
        db.CartItems.Add(new CartItem
        {
            Id = Guid.NewGuid(),
            CartId = anonymousCart.Id,
            VariantId = barnizTrans1.Id,
            Quantity = 1,
        });

        // --- A completed order (Paid) with items, payment and invoice ---
        // Totals mirror OrderService: unit prices are NET; the applied promotion
        // discounts the net subtotal; IVA/IMESI are computed on the discounted net.
        var line1Net = 2 * 890m;   // 2× Látex Interior Blanco 4L
        var line2Net = 1 * 640m;   // 1× Esmalte Negro 1L
        var subtotal = line1Net + line2Net;
        var discount = decimal.Round(subtotal * 0.10m, 2); // "Descuento Otoño" (10%)
        var discountFactor = (subtotal - discount) / subtotal;
        decimal LineTax(decimal net, decimal iva, decimal imesi)
        {
            var imesiAmount = net * discountFactor * imesi;
            var ivaAmount = (net * discountFactor + imesiAmount) * iva;
            return imesiAmount + ivaAmount;
        }
        var taxTotal = LineTax(line1Net, 0.22m, 0m) + LineTax(line2Net, 0.22m, 0m);
        var total = (subtotal - discount) + taxTotal;

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            Status = OrderStatus.Paid,
            Subtotal = decimal.Round(subtotal, 2),
            Discount = discount,
            TaxTotal = decimal.Round(taxTotal, 2),
            Total = decimal.Round(total, 2),
            PlacedAt = now.AddDays(-3),
            DeliveryMethod = DeliveryMethod.Delivery,
            ContactPhone = "099 123 456",
            ShippingAddress = "Av. 8 de Octubre 2456, Apto 3",
            ShippingCity = "Montevideo",
            Notes = "Entregar en horario de tarde.",
        };
        db.Orders.Add(order);
        db.OrderItems.AddRange(
            new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                VariantId = latexIntBlanco4.Id,
                Quantity = 2,
                UnitPriceAtPurchase = 890m,
            },
            new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                VariantId = esmalteNegro1.Id,
                Quantity = 1,
                UnitPriceAtPurchase = 640m,
            });
        db.Payments.Add(new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Provider = "MercadoPago",
            ProviderReference = "MP-DEMO-000123",
            CheckoutUrl = null,
            Status = PaymentStatus.Approved,
            Amount = decimal.Round(total, 2),
        });
        // Illustrative only — the real CFE/MVD Factura integration is still deferred.
        db.Invoices.Add(new Invoice
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Status = InvoiceStatus.Emitted,
            CfeReference = "e-Ticket Serie A N° 0001234",
        });

        // --- Audit log (a few admin write actions, so the Activity Log isn't empty) ---
        var admin = await db.Customers.FirstOrDefaultAsync(c => c.Role == CustomerRole.Admin);
        var adminEmail = admin?.Email ?? "admin@demo.uy";
        db.AuditLogs.AddRange(
            new AuditLog
            {
                Id = Guid.NewGuid(),
                Timestamp = now.AddDays(-3).AddMinutes(2),
                ActorCustomerId = admin?.Id,
                ActorEmail = adminEmail,
                Method = "POST",
                Path = "/api/products",
                StatusCode = 201,
            },
            new AuditLog
            {
                Id = Guid.NewGuid(),
                Timestamp = now.AddDays(-2).AddMinutes(17),
                ActorCustomerId = admin?.Id,
                ActorEmail = adminEmail,
                Method = "PUT",
                Path = "/api/products/" + latexInt.Id,
                StatusCode = 200,
            },
            new AuditLog
            {
                Id = Guid.NewGuid(),
                Timestamp = now.AddDays(-1).AddMinutes(41),
                ActorCustomerId = admin?.Id,
                ActorEmail = adminEmail,
                Method = "POST",
                Path = "/api/promotions",
                StatusCode = 201,
            });

        await db.SaveChangesAsync();
    }
}
