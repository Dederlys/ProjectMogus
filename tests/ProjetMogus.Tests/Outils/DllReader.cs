using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

namespace ProjetMogus.Tests;

/// <summary>
/// Ce qu'une DLL du mod contient, lu sans la charger (elle dépend du jeu) : ses classes dans
/// l'ordre où elles y sont écrites, leurs fonctions et attributs, et ses ressources embarquées.
/// L'ordre compte : MiraAPI numérote les modificateurs dans l'ordre des classes de la DLL.
/// </summary>
public sealed class DllReader
{
    private DllReader(string path)
    {
        Path = path;
    }

    public string Path { get; }

    public string AssemblyName { get; private set; } = string.Empty;

    public Version AssemblyVersion { get; private set; } = new();

    /// <summary>Classes de la DLL, dans l'ordre de sa table (celui de <c>Assembly.GetTypes()</c>).</summary>
    public List<DllType> Types { get; } = new();

    /// <summary>Ressources embarquées : nom, puis empreinte SHA-256 de leur contenu.</summary>
    public Dictionary<string, string> Resources { get; } = new(StringComparer.Ordinal);

    public static DllReader Read(string path)
    {
        var dll = new DllReader(path);
        using var file = File.OpenRead(path);
        using var pe = new PEReader(file);
        var metadata = pe.GetMetadataReader();

        var assembly = metadata.GetAssemblyDefinition();
        dll.AssemblyName = metadata.GetString(assembly.Name);
        dll.AssemblyVersion = assembly.Version;

        foreach (var handle in metadata.TypeDefinitions)
        {
            var definition = metadata.GetTypeDefinition(handle);
            var type = new DllType
            {
                FullName = FullName(metadata, handle),
                BaseType = definition.BaseType.IsNil ? string.Empty : TypeName(metadata, definition.BaseType),
            };
            type.Interfaces.AddRange(definition.GetInterfaceImplementations()
                .Select(implementation => TypeName(metadata, metadata.GetInterfaceImplementation(implementation).Interface)));
            type.Attributes.AddRange(Attributes(metadata, definition.GetCustomAttributes()).Select(attribute => attribute.Name));

            foreach (var fieldHandle in definition.GetFields())
            {
                var field = metadata.GetFieldDefinition(fieldHandle);
                var name = metadata.GetString(field.Name);
                type.Fields.Add(name);
                var constant = field.GetDefaultValue();
                if (constant.IsNil) continue;

                var value = metadata.GetConstant(constant);
                if (value.TypeCode == ConstantTypeCode.String) type.TextConstants[name] = metadata.GetBlobReader(value.Value).ReadUTF16(metadata.GetBlobReader(value.Value).Length);
            }

            foreach (var methodHandle in definition.GetMethods())
            {
                var method = metadata.GetMethodDefinition(methodHandle);
                var item = new DllMethod { Name = metadata.GetString(method.Name) };
                item.Attributes.AddRange(Attributes(metadata, method.GetCustomAttributes()));
                type.Methods.Add(item);
            }

            dll.Types.Add(type);
        }

        var resources = pe.PEHeaders.CorHeader!.ResourcesDirectory;
        foreach (var handle in metadata.ManifestResources)
        {
            var resource = metadata.GetManifestResource(handle);
            if (!resource.Implementation.IsNil) continue;

            // Chaque ressource embarquée : sa longueur sur quatre octets, puis son contenu.
            var block = pe.GetSectionData(resources.RelativeVirtualAddress).GetReader();
            block.Offset = (int)resource.Offset;
            var length = block.ReadInt32();
            var content = block.ReadBytes(length);
            dll.Resources[metadata.GetString(resource.Name)] = Hash(content);
        }

        return dll;
    }

    /// <summary>Empreinte SHA-256, en hexadécimal.</summary>
    public static string Hash(byte[] content) => Convert.ToHexString(SHA256.HashData(content));

    private static string FullName(MetadataReader metadata, TypeDefinitionHandle handle)
    {
        var definition = metadata.GetTypeDefinition(handle);
        var name = metadata.GetString(definition.Name);
        var declaring = definition.GetDeclaringType();
        if (!declaring.IsNil) return FullName(metadata, declaring) + "/" + name;

        var space = metadata.GetString(definition.Namespace);
        return space.Length == 0 ? name : space + "." + name;
    }

    private static string TypeName(MetadataReader metadata, EntityHandle handle)
    {
        switch (handle.Kind)
        {
            case HandleKind.TypeDefinition:
                return FullName(metadata, (TypeDefinitionHandle)handle);
            case HandleKind.TypeReference:
                var reference = metadata.GetTypeReference((TypeReferenceHandle)handle);
                var name = metadata.GetString(reference.Name);
                if (reference.ResolutionScope.Kind == HandleKind.TypeReference) return TypeName(metadata, (EntityHandle)reference.ResolutionScope) + "/" + name;
                var space = metadata.GetString(reference.Namespace);
                return space.Length == 0 ? name : space + "." + name;
            case HandleKind.TypeSpecification:
                // Classe générique construite (« AbstractOptionGroup<T> ») : seul le nom de la classe compte ici.
                var signature = metadata.GetBlobReader(metadata.GetTypeSpecification((TypeSpecificationHandle)handle).Signature);
                if (signature.ReadSignatureTypeCode() != SignatureTypeCode.GenericTypeInstance) return "?";
                signature.ReadSignatureTypeCode();
                return TypeName(metadata, signature.ReadTypeHandle());
            default:
                return "?";
        }
    }

    private static IEnumerable<DllAttribute> Attributes(MetadataReader metadata, CustomAttributeHandleCollection handles)
    {
        foreach (var handle in handles)
        {
            var attribute = metadata.GetCustomAttribute(handle);
            var name = attribute.Constructor.Kind switch
            {
                HandleKind.MemberReference => TypeName(metadata, metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent),
                HandleKind.MethodDefinition => FullName(metadata, metadata.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType()),
                _ => "?",
            };

            // Premier argument, quand c'est un entier sur quatre octets (numéro d'un message réseau).
            uint? number = null;
            var value = metadata.GetBlobReader(attribute.Value);
            if (value.Length >= 6 && value.ReadUInt16() == 1) number = value.ReadUInt32();
            yield return new DllAttribute(name, number);
        }
    }
}

public sealed class DllType
{
    public string FullName { get; init; } = string.Empty;

    public string BaseType { get; init; } = string.Empty;

    public List<string> Interfaces { get; } = new();

    public List<string> Attributes { get; } = new();

    public List<string> Fields { get; } = new();

    /// <summary>Constantes de texte de la classe (identifiant et numéro du mod, par exemple).</summary>
    public Dictionary<string, string> TextConstants { get; } = new(StringComparer.Ordinal);

    public List<DllMethod> Methods { get; } = new();

    /// <summary>Vrai pour une classe fabriquée par le compilateur (fonctions anonymes, coroutines).</summary>
    public bool IsCompilerMade => FullName.Contains('<');
}

public sealed class DllMethod
{
    public string Name { get; init; } = string.Empty;

    public List<DllAttribute> Attributes { get; } = new();
}

/// <param name="Name">Nom complet de la classe de l'attribut.</param>
/// <param name="Number">Son premier argument s'il a la taille d'un entier de quatre octets (sinon sans valeur fiable).</param>
public readonly record struct DllAttribute(string Name, uint? Number);
