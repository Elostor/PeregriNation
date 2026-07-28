using RasyoMed.DAL;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RasyoMed.WEBUI.Model
{
    // Manuel olarak girilen key = Model ismi, value = null olmaması gereken değişken listesi
    public static class RequiredFields
    {
        // Diğer modeller ve gerekli alanlar buraya eklenebilir
        public static readonly Dictionary<Type, string[]> Hash = new Dictionary<Type, string[]>
    {
            {
                typeof(Hasta),
                new string[] {  "HastaKabulId", "HbysDosyaId", "HekimId", "KesinTani", "YatakId", "SYSTakipNo" }
            },
            {
                typeof(Personel),
                new string[] { "Id", "Adi", "Soyadi", "PersonelFotoPath", "SicilDiplomaNo", "HBYSUserId", "HBYSHekimId" }
            },
            {
                typeof(HastaKabul),
                new string[] { "YatakId", "KesinTani" }
            }
    };
    }

    // Modeller için nullable olmaması gereken alanları bulur. Veri tabanından haritalandırma yapılarak üretilen değişkenleri bu finder elemanı ile sarıp 3
    // farklı şekilde kontrol yapılabilir:
    // 1. Manuel olarak RequiredFields.Hash dictionary'sine ekleyerek
    // 2. Modelin property'leri üzerinden reflection ile kontrol ederek
    // 3. AllNumFields fonksiyonu çağrılırken bir adet array verilerek
    public static class NullFieldFinder
    {
        // Class dosyası içinden Nullable olan non-primitive değişkenleri bulur ve listeler.
        public static string[] ReflectionForType<T>()
        {
            var type = typeof(T);

            return type.GetProperties()
            .Where(p => !p.PropertyType.IsValueType                          
                        || Nullable.GetUnderlyingType(p.PropertyType) != null) 
            .Select(p => p.Name)
            .ToArray();
        }

        public static List<string>? AllNumFields<T>(T model, bool useReflection) where T : class
        {
            List<string> nullFields = new List<string>();

            var type = typeof(T);
            string[] requiredFields;

            if (useReflection) 
            {
                requiredFields = ReflectionForType<T>();
            } else
            {
                if (RequiredFields.Hash.ContainsKey(typeof(T))) {
                    requiredFields = RequiredFields.Hash[typeof(T)];
                } else
                {
                    requiredFields = ReflectionForType<T>();
                }
            }

            foreach (var field in requiredFields)
            {
                var property = type.GetProperty(field);

                if (property == null) continue;

                var value = property.GetValue(model);

                if (value == null) nullFields.Add(field);
            }

            return nullFields;
        }

        public static List<string>? AllNumFields<T>(T model, string[] requiredFieldsManual) where T : class
        {
            List<string> nullFields = new List<string>();

            var type = typeof(T);
            string[] requiredFields = requiredFieldsManual;

            foreach (var field in requiredFields)
            {
                var property = type.GetProperty(field);

                if (property == null) continue;

                var value = property.GetValue(model);

                if (value == null) nullFields.Add(field);
            }

            return nullFields;
        }
    }
}
