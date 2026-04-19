namespace Operix.Application.Helpers;

public static class DocumentValidator
{
    public static bool IsValidCpf(string cpf)
    {
        cpf = new string(cpf.Where(char.IsDigit).ToArray());
        if (cpf.Length != 11 || cpf.Distinct().Count() == 1) return false;

        int sum = 0;
        for (int i = 0; i < 9; i++) sum += (cpf[i] - '0') * (10 - i);
        int first = (sum * 10 % 11) % 10;
        if (first != cpf[9] - '0') return false;

        sum = 0;
        for (int i = 0; i < 10; i++) sum += (cpf[i] - '0') * (11 - i);
        int second = (sum * 10 % 11) % 10;
        return second == cpf[10] - '0';
    }

    public static bool IsValidCnpj(string cnpj)
    {
        cnpj = new string(cnpj.Where(char.IsDigit).ToArray());
        if (cnpj.Length != 14 || cnpj.Distinct().Count() == 1) return false;

        int[] weights1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int[] weights2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

        int sum = 0;
        for (int i = 0; i < 12; i++) sum += (cnpj[i] - '0') * weights1[i];
        int first = sum % 11 < 2 ? 0 : 11 - (sum % 11);
        if (first != cnpj[12] - '0') return false;

        sum = 0;
        for (int i = 0; i < 13; i++) sum += (cnpj[i] - '0') * weights2[i];
        int second = sum % 11 < 2 ? 0 : 11 - (sum % 11);
        return second == cnpj[13] - '0';
    }
}
