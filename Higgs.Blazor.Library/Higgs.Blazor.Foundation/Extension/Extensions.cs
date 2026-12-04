using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Data;
using Higgs.Blazor.Foundation.Model;
using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using System.Net.NetworkInformation;

namespace Higgs.Blazor.Foundation.Extension
{
    public static class Extensions
    {
        #region ToDTO

        public static T Next<T>(this T src) where T : struct
        {
            if (!typeof(T).IsEnum) throw new ArgumentException(string.Format("Argument {0} is not an Enum", typeof(T).FullName));

            T[] Arr = (T[])Enum.GetValues(src.GetType());
            int j = Array.IndexOf(Arr, src) + 1;
            return Arr.Length == j ? Arr[0] : Arr[j];
        }

        public static T Previous<T>(this T src) where T : struct
        {
            if (!typeof(T).IsEnum) throw new ArgumentException(string.Format("Argument {0} is not an Enum", typeof(T).FullName));

            T[] Arr = (T[])Enum.GetValues(src.GetType());
            int j = Array.IndexOf(Arr, src) - 1;
            return Arr.Length == j ? Arr[0] : Arr[j];
        }




        public static string DisplayText(this Enum value)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            Type type = value.GetType();
            if (Attribute.IsDefined(type, typeof(FlagsAttribute)))
            {
                var sb = new System.Text.StringBuilder();

                foreach (Enum field in Enum.GetValues(type))
                {
                    if (Convert.ToInt64(field) == 0 && Convert.ToInt32(value) > 0)
                        continue;

                    if (value.HasFlag(field))
                    {
                        if (sb.Length > 0)
                            sb.Append(", ");

                        var f = type.GetField(field.ToString());
                        var da = (DisplayAttribute)Attribute.GetCustomAttribute(f, typeof(DisplayAttribute));
                        sb.Append(da?.ShortName ?? da?.Name ?? field.ToString());
                    }
                }

                return sb.ToString();
            }
            else
            {
                var f = type.GetField(value.ToString());
                if (f != null)
                {
                    var da = (DisplayAttribute)Attribute.GetCustomAttribute(f, typeof(DisplayAttribute));
                    if (da != null)
                        return da.ShortName ?? da.Name;
                }
            }

            return value.ToString();
        }

        public static TokenDTO ToDTO(this TokenModel model)
        {
            if (model == null)
                return null;

            var dto = new TokenDTO();
            dto.Token = model.Token;
            dto.RefreshToken = model.RefreshToken;

            return dto;
        }

        #endregion ToDTO

        #region ToDTOs

        #endregion ToDTOs

        #region ToModel

        public static TokenModel? ToModel(this TokenDTO dto)
        {
            if (dto == null)
                return null;

            var model = new TokenModel();
            model.Token = dto.Token;
            model.RefreshToken = dto.RefreshToken;

            return model;
        }

        public static UserModel ToModel(this UserModel dto)
        {
            if (dto == null)
                return null;

            var model = new UserModel();
            model.FirstName = dto.FirstName;
            model.LastName = dto.LastName;
            model.Email = dto.Email;
            model.ModifiedDate = dto.ModifiedDate;

            return model;
        }

        #endregion ToModel

        #region ToModels

        public static List<TokenModel> ToModels(this IEnumerable<TokenDTO> dtos)
        {
            var entities = new List<TokenModel>();

            if (dtos.IsNullOrEmpty())
                return entities;

            entities.AddRange(from dto in dtos where dto != null select dto.ToModel());

            return entities;
        }

        public static List<UserModel> ToModels(this IEnumerable<UserModel> dtos)
        {
            var entities = new List<UserModel>();

            if (dtos.IsNullOrEmpty())
                return entities;

            entities.AddRange(from dto in dtos where dto != null select dto.ToModel());

            return entities;
        }

        #endregion ToModels

        #region ToEntity       

        #endregion ToEntity

        #region ToEntities       

        #endregion ToEntities

        #region Miscellaneous

        private static void SetBaseProperties(BaseDTO dto, Entity entity)
        {
            if (dto != null && entity != null)
            {
                entity.Id = dto.Id;
                entity.Source = dto.Source;
                entity.IsDeleted = dto.IsDeleted;
                entity.CompanyId = dto.CompanyId;
                entity.ModifiedDt = dto.ModifiedDt;
            }
        }


        public static Dictionary<string, object> ParseJsonToDictionary(this string jsonString)
        {
            var dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(jsonString);
            return ConvertToDictionary(dict);
        }

        private static Dictionary<string, object> ConvertToDictionary(Dictionary<string, object> dict)
        {
            var result = new Dictionary<string, object>();
            foreach (var kvp in dict)
            {
                if (kvp.Value is Dictionary<string, object> nestedDict)
                {
                    var nestedFlat = ConvertToDictionary(nestedDict);
                    foreach (var nestedKvp in nestedFlat)
                    {
                        result.Add($"{kvp.Key}.{nestedKvp.Key}", nestedKvp.Value);
                    }
                }
                else
                {
                    result.Add(kvp.Key, kvp.Value);
                }
            }
            return result;
        }

        #endregion Miscellaneous
    }
}
