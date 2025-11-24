using System;

namespace BarcodeGenerator
{
    class Program
    {
        static void Main(string[] args)
        {
            var generator = new BarcodeGenerator();
            generator.Run(numIterations: 5, initialCode: "11213612382509050381");
        }
    }
}

