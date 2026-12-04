using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace Server.Services.Tests
{
    [TestFixture]
    public sealed class TestsMissionEvaluationMapper
    {
        public static IEnumerable<TestCaseData> EvaluationValues()
        {
            Type mapper = GetMapper();
            foreach (string name in new[] { "MapObjectiveStatus", "MapAttemptStatus", "MapFailureReason" })
            {
                Type sourceType = mapper.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)
                    .GetParameters()[0].ParameterType;
                foreach (object value in Enum.GetValues(sourceType))
                {
                    yield return new TestCaseData(name, value).SetName(mapper.Name + "." + name + "." + value);
                }
            }
        }

        [TestCaseSource(nameof(EvaluationValues))]
        public void MapEnum_DeclaredValue_PreservesSemanticName(string methodName, object value)
        {
            MethodInfo method = GetMapper().GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic);
            string expectedName = Enum.GetName(value.GetType(), value);

            object actual = method.Invoke(null, new[] { value });

            Assert.That(Enum.GetName(method.ReturnType, actual), Is.EqualTo(expectedName));
        }

        [TestCase("MapObjectiveStatus")]
        [TestCase("MapAttemptStatus")]
        [TestCase("MapFailureReason")]
        public void MapEnum_UndefinedValue_RejectsInvalidValue(string methodName)
        {
            MethodInfo mappingMethod = GetMapper().GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic);
            Type sourceType = mappingMethod.GetParameters()[0].ParameterType;
            object unknownValue = Enum.ToObject(sourceType, int.MinValue);

            TestDelegate mapUnknownValue = () => mappingMethod.Invoke(null, new[] { unknownValue });

            Assert.That(mapUnknownValue,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCase("MapObjectiveStatus")]
        [TestCase("MapAttemptStatus")]
        [TestCase("MapFailureReason")]
        public void MapEnum_UndefinedValue_IdentifiesInvalidParameter(string methodName)
        {
            MethodInfo mappingMethod = GetMapper().GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic);
            Type sourceType = mappingMethod.GetParameters()[0].ParameterType;
            object unknownValue = Enum.ToObject(sourceType, int.MinValue);

            TestDelegate mapUnknownValue = () => mappingMethod.Invoke(null, new[] { unknownValue });

            Assert.That(mapUnknownValue,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.Property("ParamName")
                .EqualTo(mappingMethod.GetParameters()[0].Name));
        }

        private static Type GetMapper()
        {
            return typeof(global::Application.UseCases.MatchUseCase).Assembly
                .GetType("Application.UseCases.MissionEvaluationMapper", true);
        }
    }
}
