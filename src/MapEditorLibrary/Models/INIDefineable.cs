using Rampastring.Tools;
using System.Globalization;
using System.Reflection;

namespace MapEditorLibrary.Models;

[AttributeUsage(AttributeTargets.Property)]
public class INIAttribute : Attribute
{
    public bool INIDefined { get; }

    public bool WriteIfDefault { get; } = true;

    public object DefaultValue { get; }

    public INIAttribute(bool iniDefined)
    {
        INIDefined = iniDefined;
    }

    public INIAttribute(bool iniDefined, bool writeIfDefault, object defaultValue)
    {
        INIDefined = iniDefined;
        WriteIfDefault = writeIfDefault;
        DefaultValue = defaultValue;
    }
}

/// <summary>
/// Sets the INI key of a property when the key cannot be the property's name,
/// for example Ares and Phobos keys that contain dots, like "Art.Facings".
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class INIKeyAttribute : Attribute
{
    public string Key { get; }

    public INIKeyAttribute(string key)
    {
        Key = key;
    }
}

public abstract class INIDefineable
{
    /// <summary>
    /// The boolean string style to use when writing this object's properties to an INI file.
    /// </summary>
    [INI(false)]
    public BooleanStringStyle BooleanStringStyle { get; set; } = BooleanStringStyle.YESNO_LOWERCASE;

    /// <summary>
    /// Returns the INI key of a property: its <see cref="INIKeyAttribute"/> key if it has one, otherwise its name.
    /// </summary>
    private static string GetIniKey(PropertyInfo property)
    {
        var iniKeyAttribute = (INIKeyAttribute)Attribute.GetCustomAttribute(property, typeof(INIKeyAttribute));
        return iniKeyAttribute?.Key ?? property.Name;
    }

    public virtual void ReadPropertiesFromIniSection(IniSection iniSection)
    {
        var type = GetType();
        var propertyInfos = type.GetProperties();

        foreach (var property in propertyInfos)
        {
            var propertyType = property.PropertyType;

            var iniAttribute = (INIAttribute)Attribute.GetCustomAttribute(property, typeof(INIAttribute));
            if (iniAttribute != null)
            {
                if (!iniAttribute.INIDefined)
                {
                    continue;
                }
            }

            string key = GetIniKey(property);

            if (propertyType.IsEnum)
            {
                if (!property.CanWrite)
                    continue;

                string value = iniSection.GetStringValue(key, string.Empty);

                if (string.IsNullOrEmpty(value))
                    continue;

                property.SetValue(this, Enum.Parse(propertyType, value), null);
                continue;
            }

            var setter = property.GetSetMethod();

            if (setter == null)
                continue;

            if (propertyType.Equals(typeof(int)))
                setter.Invoke(this, new object[] { iniSection.GetIntValue(key, (int)property.GetValue(this, null)) });
            else if (propertyType.Equals(typeof(double)))
                setter.Invoke(this, new object[] { iniSection.GetDoubleValue(key, (double)property.GetValue(this, null)) });
            else if (propertyType.Equals(typeof(float)))
                setter.Invoke(this, new object[] { iniSection.GetSingleValue(key, (float)property.GetValue(this, null)) });
            else if (propertyType.Equals(typeof(bool)))
                setter.Invoke(this, new object[] { iniSection.GetBooleanValue(key, (bool)property.GetValue(this, null)) });
            else if (propertyType.Equals(typeof(string)))
                setter.Invoke(this, new object[] { iniSection.GetStringValue(key, (string)property.GetValue(this, null)) });
            else if (propertyType.Equals(typeof(byte)))
                setter.Invoke(this, new object[] { (byte)Math.Min(byte.MaxValue, iniSection.GetIntValue(key, (byte)property.GetValue(this, null))) });
            else if (propertyType.Equals(typeof(char)))
                setter.Invoke(this, new object[] { iniSection.GetStringValue(key, ((char)property.GetValue(this, null)).ToString())[0] });
            else if (propertyType.Equals(typeof(int?)))
            {
                if (int.TryParse(iniSection.GetStringValue(key, ""), CultureInfo.InvariantCulture, out int value))
                    setter.Invoke(this, new object[] { value });
            }
            else if (propertyType.Equals(typeof(double?)))
            {
                if (double.TryParse(iniSection.GetStringValue(key, ""), CultureInfo.InvariantCulture, out double value))
                    setter.Invoke(this, new object[] { value });
            }
            else if (propertyType.Equals(typeof(float?)))
            {
                if (float.TryParse(iniSection.GetStringValue(key, ""), CultureInfo.InvariantCulture, out float value))
                    setter.Invoke(this, new object[] { value });
            }
            else if (propertyType.Equals(typeof(bool?)))
            {
                if (iniSection.KeyExists(key))
                {
                    setter.Invoke(this, new object[] { iniSection.GetBooleanValue(key, ((bool?)property.GetValue(this, null)).GetValueOrDefault()) });
                }
            }
            else if (propertyType.Equals(typeof(List<string>)))
            {
                // Lists are read from several INIs (Rules, EditorRules, the map), so only a defined key can replace the list.
                // An undefined key still gives an empty list instead of null, as the code using the lists expects.
                if (iniSection.KeyExists(key))
                    setter.Invoke(this, new object[] { iniSection.GetListValue(key, ',', (s) => s) });
                else if (property.GetValue(this, null) == null)
                    setter.Invoke(this, new object[] { new List<string>() });
            }
        }
    }


    public virtual void WritePropertiesToIniSection(IniSection iniSection)
    {
        var type = GetType();
        var propertyInfos = type.GetProperties();

        foreach (var property in propertyInfos)
        {
            var propertyType = property.PropertyType;

            var getter = property.GetMethod;
            if (getter == null)
                continue;

            string key = GetIniKey(property);

            var iniAttribute = (INIAttribute)Attribute.GetCustomAttribute(property, typeof(INIAttribute));
            if (iniAttribute != null)
            {
                if (!iniAttribute.INIDefined)
                    continue;

                if (!iniAttribute.WriteIfDefault)
                {
                    object val = property.GetValue(this, null);
                    if ((val != null && val.Equals(iniAttribute.DefaultValue)) || (val == null && iniAttribute.DefaultValue == null))
                    {
                        iniSection.RemoveKey(key);
                        continue;
                    }
                }
            }

            if (propertyType.IsEnum)
            {
                iniSection.SetStringValue(key, property.GetValue(this).ToString());
                continue;
            }

            var setter = property.GetSetMethod();

            if (setter == null)
                continue;

            if (propertyType.Equals(typeof(int)))
                iniSection.SetIntValue(key, (int)getter.Invoke(this, null));
            else if (propertyType.Equals(typeof(byte)))
                iniSection.SetIntValue(key, (int)getter.Invoke(this, null));
            else if (propertyType.Equals(typeof(double)))
                iniSection.SetDoubleValue(key, (double)getter.Invoke(this, null));
            else if (propertyType.Equals(typeof(float)))
                iniSection.SetFloatValue(key, (float)getter.Invoke(this, null));
            else if (propertyType.Equals(typeof(bool)))
                iniSection.SetBooleanValue(key, (bool)getter.Invoke(this, null), BooleanStringStyle);
            else if (propertyType.Equals(typeof(string)))
            {
                string value = (string)getter.Invoke(this, null);

                if (value != null)
                    iniSection.SetStringValue(key, value);
                else
                    iniSection.RemoveKey(key);
            }
            else if (propertyType.Equals(typeof(int?)))
            {
                int? value = (int?)getter.Invoke(this, null);

                if (value != null)
                    iniSection.SetIntValue(key, value.Value);
                else
                    iniSection.RemoveKey(key);
            }
            else if (propertyType.Equals(typeof(double?)))
            {
                double? value = (double?)getter.Invoke(this, null);

                if (value != null)
                    iniSection.SetDoubleValue(key, value.Value);
                else
                    iniSection.RemoveKey(key);
            }
            else if (propertyType.Equals(typeof(float?)))
            {
                float? value = (float?)getter.Invoke(this, null);

                if (value != null)
                    iniSection.SetFloatValue(key, value.Value);
                else
                    iniSection.RemoveKey(key);
            }
            else if (propertyType.Equals(typeof(bool?)))
            {
                bool? value = (bool?)getter.Invoke(this, null);

                if (value != null)
                    iniSection.SetBooleanValue(key, value.Value, BooleanStringStyle);
                else
                    iniSection.RemoveKey(key);
            }
        }
    }

    private static HashSet<Type> typesToErase = new HashSet<Type>()
    {
        typeof(int),
        typeof(byte),
        typeof(double),
        typeof(float),
        typeof(bool),
        typeof(string),
        typeof(int?),
        typeof(double?),
        typeof(float?),
        typeof(bool?)
    };

    public void ErasePropertiesFromIniSection(IniSection iniSection)
    {
        var type = GetType();
        var propertyInfos = type.GetProperties();

        foreach (var property in propertyInfos)
        {
            var propertyType = property.PropertyType;

            var getter = property.GetMethod;
            if (getter == null)
                continue;

            var iniAttribute = (INIAttribute)Attribute.GetCustomAttribute(property, typeof(INIAttribute));
            if (iniAttribute != null)
            {
                if (!iniAttribute.INIDefined)
                    continue;
            }

            string key = GetIniKey(property);

            var setter = property.GetSetMethod();

            if (setter == null)
                continue;

            if (propertyType.IsEnum)
            {
                iniSection.RemoveKey(key);
                continue;
            }

            if (typesToErase.Contains(propertyType))
                iniSection.RemoveKey(key);
        }
    }
}
