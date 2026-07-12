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

        // --- Promotions (targeted + store-wide — see design/adr/0004-promotion-targeting.md) ---
        Promotion Promo(string name, DiscountType type, decimal value, bool stackable, int startsAgoDays, int endsInDays)
            => new()
            {
                Id = Guid.NewGuid(),
                Name = name,
                DiscountType = type,
                Value = value,
                Stackable = stackable,
                StartsAt = now.AddDays(-startsAgoDays),
                EndsAt = now.AddDays(endsInDays),
            };
        PromotionTarget Target(Promotion promo, PromotionTargetType type, Guid targetId)
            => new() { Id = Guid.NewGuid(), PromotionId = promo.Id, TargetType = type, TargetId = targetId };

        var promoLatex = Promo("20% en Látex", DiscountType.Percentage, 20m, false, 7, 21);
        var promoSherwin = Promo("Sherwin-Williams -15%", DiscountType.Percentage, 15m, false, 3, 25);
        var promoAuto = Promo("Temporada Automotriz -10%", DiscountType.Percentage, 10m, false, 5, 30);
        var promoImper = Promo("Ahorro en Impermeabilizantes ($300)", DiscountType.Fixed, 300m, false, 5, 30);
        var promoBienvenida = Promo("Bienvenida -5% (acumulable)", DiscountType.Percentage, 5m, true, 10, 40);
        var promoExpirada = Promo("Liquidación de Verano", DiscountType.Percentage, 15m, false, 120, -30);

        db.Promotions.AddRange(promoLatex, promoSherwin, promoAuto, promoImper, promoBienvenida, promoExpirada);
        db.PromotionTargets.AddRange(
            Target(promoLatex, PromotionTargetType.Category, latex.Id),           // + sus subcategorías
            Target(promoSherwin, PromotionTargetType.Brand, sherwin.Id),
            Target(promoAuto, PromotionTargetType.Section, automotriz.Id),
            Target(promoImper, PromotionTargetType.Category, impermeabilizantes.Id));
        // promoBienvenida = sin targets = toda la tienda (acumulable); promoExpirada = vencida.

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
                LineDiscount = 178m, // 10% of 2×890
            },
            new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                VariantId = esmalteNegro1.Id,
                Quantity = 1,
                UnitPriceAtPurchase = 640m,
                LineDiscount = 64m, // 10% of 1×640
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

        // ===== Bulk catalog + more customers/orders — makes the store feel fully stocked =====
        var extraBrands = new[] { "Kolor", "Recuplast", "Dulux", "Suvinil" }
            .Select(n => new Brand { Id = Guid.NewGuid(), Name = n }).ToArray();
        db.Brands.AddRange(extraBrands);

        var brandCycle = new[] { inca, tersuave, sinteplast, sherwin, colorin }.Concat(extraBrands).ToArray();
        var palette = new[]
        {
            "1e40af", "b91c1c", "065f46", "7c3aed", "92400e", "0ea5e9",
            "111827", "6b7280", "be123c", "047857", "c2410c", "4338ca",
        };
        var colorNames = new[]
        {
            "Blanco", "Negro", "Gris", "Rojo", "Azul", "Verde",
            "Amarillo", "Beige", "Marrón", "Celeste", "Naranja", "Bordó",
        };

        // Strip accents so placehold.co label text stays clean ASCII.
        static string Ascii(string s)
        {
            var decomposed = s.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();
            foreach (var ch in decomposed)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch)
                    != System.Globalization.UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC);
        }

        var orderable = new List<(Variant Variant, decimal Unit)>();
        var seq = 0;

        void AddLineup((string Name, Category Category, decimal Price)[] lineup, Section section, string codePrefix)
        {
            foreach (var (name, category, price) in lineup)
            {
                var brand = brandCycle[seq % brandCycle.Length];
                var bg = palette[seq % palette.Length];
                var code = $"{codePrefix}-{1100 + seq:D4}";
                var product = NewProduct(code, name, $"{name} — línea demo del catálogo.",
                    section, category, brand, price, bg, Ascii(name));

                var variantCount = 2 + (seq % 2); // 2 or 3 variants each
                for (var i = 0; i < variantCount; i++)
                {
                    var color = colorNames[(seq + i) % colorNames.Length];
                    var liters = i == 0 ? 1m : i == 1 ? 4m : 20m;
                    var stock = (seq + i) % 6 == 0 ? 0 : 8 + (seq * 7 + i * 11) % 90; // some out of stock
                    var variant = NewVariant(product, $"{code}-{i + 1}", color, liters, stock);
                    if (stock > 0)
                    {
                        orderable.Add((variant, price));
                    }
                }

                seq++;
            }
        }

        AddLineup(new (string, Category, decimal)[]
        {
            ("Látex Interior Mate", latexInterior, 850m),
            ("Látex Interior Satinado", latexInterior, 980m),
            ("Látex Exterior Acrílico", latexExterior, 1350m),
            ("Látex Exterior Elastomérico", latexExterior, 1620m),
            ("Esmalte al Agua Satinado", esmaltes, 720m),
            ("Esmalte Sintético Mate", esmaltes, 690m),
            ("Barniz Marino", esmaltes, 1180m),
            ("Impermeabilizante Fibrado", impermeabilizantes, 2450m),
            ("Impermeabilizante Transitable", impermeabilizantes, 2890m),
            ("Fondo Fijador al Agua", latex, 640m),
            ("Pintura para Piscinas", latex, 1990m),
            ("Pintura Antihongos", latexInterior, 1120m),
            ("Cielorraso Blanco Mate", latexInterior, 760m),
            ("Pintura para Pizarrón", esmaltes, 540m),
            ("Enduido Exterior", latexExterior, 610m),
            ("Sellador Acrílico", impermeabilizantes, 830m),
        }, casa, "PIN");

        AddLineup(new (string, Category, decimal)[]
        {
            ("Laca Acrílica Automotriz", lacas, 1690m),
            ("Primer Antióxido Automotriz", lacas, 940m),
            ("Masilla Plástica Bicomponente", lacas, 720m),
            ("Barniz 2K Rápido", barnices, 2050m),
            ("Barniz Poliuretánico Mate", barnices, 1870m),
            ("Aerosol Alta Temperatura", aerosoles, 480m),
            ("Aerosol Imprimación Gris", aerosoles, 450m),
            ("Aerosol Negro Mate", aerosoles, 420m),
            ("Antióxido Cromato", lacas, 690m),
            ("Diluyente Universal", barnices, 380m),
            ("Pulimento Restaurador", barnices, 560m),
            ("Cera Protectora para Autos", barnices, 640m),
        }, automotriz, "AUT");

        // More customers, each with an order in a different state (Paid / Delivered /
        // PaymentPending / Processing / Cancelled / Shipped) + payment (+ invoice where paid).
        var buyers = new (string Email, string Name)[]
        {
            ("juan.perez@demo.uy", "Juan Pérez"),
            ("ana.rodriguez@demo.uy", "Ana Rodríguez"),
            ("lucia.fernandez@demo.uy", "Lucía Fernández"),
            ("diego.martinez@demo.uy", "Diego Martínez"),
            ("sofia.gomez@demo.uy", "Sofía Gómez"),
            ("pablo.silva@demo.uy", "Pablo Silva"),
        };
        var orderFlow = new (OrderStatus Status, PaymentStatus Pay, bool Invoice)[]
        {
            (OrderStatus.Paid, PaymentStatus.Approved, true),
            (OrderStatus.Delivered, PaymentStatus.Approved, true),
            (OrderStatus.PaymentPending, PaymentStatus.Pending, false),
            (OrderStatus.Processing, PaymentStatus.Approved, true),
            (OrderStatus.Cancelled, PaymentStatus.Rejected, false),
            (OrderStatus.Shipped, PaymentStatus.Approved, true),
        };
        var providers = new[] { "MercadoPago", "dLocal" };

        for (var b = 0; b < buyers.Length; b++)
        {
            var buyer = new Customer
            {
                Id = Guid.NewGuid(),
                Email = buyers[b].Email,
                FullName = buyers[b].Name,
                Role = CustomerRole.Customer,
                PasswordHash = string.Empty,
            };
            buyer.PasswordHash = hasher.Hash(buyer, "Demo1234!");
            db.Customers.Add(buyer);

            var (status, pay, withInvoice) = orderFlow[b % orderFlow.Length];

            var lineCount = 1 + (b % 3);
            var lines = new List<(Variant Variant, decimal Unit, int Qty)>();
            for (var k = 0; k < lineCount && orderable.Count > 0; k++)
            {
                var pick = orderable[(b * 7 + k * 13) % orderable.Count];
                lines.Add((pick.Variant, pick.Unit, 1 + ((b + k) % 3)));
            }

            var sub = lines.Sum(l => l.Unit * l.Qty);
            var discPct = b % 2 == 0 ? 0.10m : 0m;
            var disc = decimal.Round(sub * discPct, 2);
            var factor = sub > 0 ? (sub - disc) / sub : 0m;
            var tax = lines.Sum(l => decimal.Round(l.Unit * l.Qty * factor * 0.22m, 2));

            var ord = new Order
            {
                Id = Guid.NewGuid(),
                CustomerId = buyer.Id,
                Status = status,
                Subtotal = decimal.Round(sub, 2),
                Discount = disc,
                TaxTotal = decimal.Round(tax, 2),
                Total = decimal.Round((sub - disc) + tax, 2),
                PlacedAt = now.AddDays(-(b + 1) * 2),
                DeliveryMethod = b % 2 == 0 ? DeliveryMethod.Delivery : DeliveryMethod.Pickup,
                ContactPhone = $"09{b}1234{b}{b}",
                ShippingAddress = b % 2 == 0 ? $"Calle Demo {1000 + b}" : null,
                ShippingCity = b % 2 == 0 ? "Montevideo" : null,
            };
            db.Orders.Add(ord);
            foreach (var l in lines)
            {
                db.OrderItems.Add(new OrderItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = ord.Id,
                    VariantId = l.Variant.Id,
                    Quantity = l.Qty,
                    UnitPriceAtPurchase = l.Unit,
                    LineDiscount = decimal.Round(l.Unit * l.Qty * discPct, 2),
                });
            }
            db.Payments.Add(new Payment
            {
                Id = Guid.NewGuid(),
                OrderId = ord.Id,
                Provider = providers[b % providers.Length],
                ProviderReference = $"{providers[b % providers.Length].ToUpperInvariant()}-DEMO-{1000 + b}",
                Status = pay,
                Amount = ord.Total,
            });
            if (withInvoice)
            {
                db.Invoices.Add(new Invoice
                {
                    Id = Guid.NewGuid(),
                    OrderId = ord.Id,
                    Status = InvoiceStatus.Emitted,
                    CfeReference = $"e-Ticket Serie A N° {2000 + b}",
                });
            }
        }

        await db.SaveChangesAsync();
    }
}
