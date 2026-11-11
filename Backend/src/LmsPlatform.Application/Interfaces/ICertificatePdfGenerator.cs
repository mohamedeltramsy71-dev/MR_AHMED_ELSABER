using LmsPlatform.Application.DTOs.Certificates;

namespace LmsPlatform.Application.Interfaces;

public interface ICertificatePdfGenerator
{
    byte[] Generate(CertificateData data);
}