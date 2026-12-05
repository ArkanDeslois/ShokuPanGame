// Versión mínima de la API de NUnit que usan las pruebas del núcleo, para poder correrlas
// fuera de Unity sin descargar paquetes. Dentro de Unity las mismas pruebas usan el NUnit real.
using System;
using System.Collections.Generic;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class TestFixtureAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class SetUpAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class TestCaseAttribute : Attribute
    {
        public object[] Arguments { get; private set; }
        public TestCaseAttribute(params object[] arguments) { Arguments = arguments; }
    }

    public sealed class AssertionException : Exception
    {
        public AssertionException(string message) : base(message) { }
    }

    public static class TestContext
    {
        public static void WriteLine(string text) { Console.WriteLine(text); }
    }

    public static class Assert
    {
        static void Throw(string what, string message)
        {
            throw new AssertionException(string.IsNullOrEmpty(message) ? what : what + " — " + message);
        }

        public static void IsTrue(bool condition, string message = null)
        {
            if (!condition) Throw("Se esperaba true", message);
        }

        public static void IsFalse(bool condition, string message = null)
        {
            if (condition) Throw("Se esperaba false", message);
        }

        public static void IsNull(object value, string message = null)
        {
            if (value != null) Throw("Se esperaba null y fue " + value, message);
        }

        public static void IsNotNull(object value, string message = null)
        {
            if (value == null) Throw("No se esperaba null", message);
        }

        public static void AreEqual(object expected, object actual, string message = null)
        {
            if (!Equals(expected, actual)) Throw("Se esperaba <" + expected + "> y fue <" + actual + ">", message);
        }

        public static void AreEqual(float expected, float actual, float delta, string message = null)
        {
            if (Math.Abs(expected - actual) > delta)
                Throw("Se esperaba <" + expected + "> ± " + delta + " y fue <" + actual + ">", message);
        }

        public static void AreNotEqual(object notExpected, object actual, string message = null)
        {
            if (Equals(notExpected, actual)) Throw("No se esperaba <" + actual + ">", message);
        }

        public static void Greater(IComparable a, IComparable b, string message = null)
        {
            if (a.CompareTo(b) <= 0) Throw("Se esperaba <" + a + "> mayor que <" + b + ">", message);
        }

        public static void GreaterOrEqual(IComparable a, IComparable b, string message = null)
        {
            if (a.CompareTo(b) < 0) Throw("Se esperaba <" + a + "> mayor o igual que <" + b + ">", message);
        }

        public static void Less(IComparable a, IComparable b, string message = null)
        {
            if (a.CompareTo(b) >= 0) Throw("Se esperaba <" + a + "> menor que <" + b + ">", message);
        }

        public static void LessOrEqual(IComparable a, IComparable b, string message = null)
        {
            if (a.CompareTo(b) > 0) Throw("Se esperaba <" + a + "> menor o igual que <" + b + ">", message);
        }

        public static void Fail(string message = null)
        {
            Throw("Fallo", message);
        }
    }
}
