using System.Collections.Generic;
using System.Reflection;
using CesiumForUnity;
using NUnit.Framework;
using UnityEngine;

public sealed class CesiumHeadsetCameraTests
{
    private readonly List<GameObject> objects = new();
    private WorldLookup lookup;
    private CesiumCameraManager manager;
    private Camera headset;

    [SetUp]
    public void SetUp()
    {
        // Keep Awake and the singleton out of these isolated lifecycle tests.
        var root = CreateObject("Lookup");
        root.SetActive(false);
        lookup = root.AddComponent<WorldLookup>();
        manager = CreateObject("Manager").AddComponent<CesiumCameraManager>();
        headset = CreateObject("Headset").AddComponent<Camera>();
    }

    [TearDown]
    public void TearDown()
    {
        if (lookup != null)
        {
            Invoke("OnDisable");
        }
        for (int i = objects.Count - 1; i >= 0; i--)
        {
            if (objects[i] != null)
            {
                Object.DestroyImmediate(objects[i]);
            }
        }
        objects.Clear();
    }

    [Test]
    public void RepeatedUpdatesRegisterOnceAndPreserveOtherCameras()
    {
        var other = CreateObject("Dashboard").AddComponent<Camera>();
        manager.additionalCameras.Add(other);
        Update(manager, headset);
        Update(manager, headset);
        CollectionAssert.AreEqual(new[] { other, headset }, manager.additionalCameras);

        Update(manager, null);
        CollectionAssert.AreEqual(new[] { other }, manager.additionalCameras);
    }

    [Test]
    public void PreexistingHeadsetRegistrationIsNotOwnedOrRemoved()
    {
        manager.additionalCameras.Add(headset);
        Update(manager, headset);
        Update(manager, null);
        Invoke("OnDisable");
        CollectionAssert.AreEqual(new[] { headset }, manager.additionalCameras);
    }

    [Test]
    public void NullCameraUnregistersOwnedCamera()
    {
        Update(manager, headset);
        Update(manager, null);
        Assert.That(manager.additionalCameras, Is.Empty);
    }

    [Test]
    public void DisabledCameraUnregistersAndCanRegisterAgain()
    {
        Update(manager, headset);
        headset.enabled = false;
        Update(manager, headset);
        Assert.That(manager.additionalCameras, Is.Empty);
        headset.enabled = true;
        Update(manager, headset);
        CollectionAssert.AreEqual(new[] { headset }, manager.additionalCameras);
    }

    [Test]
    public void ReplacementRemovesOnlyThePreviousOwnedCamera()
    {
        var replacement = CreateObject("Replacement").AddComponent<Camera>();
        Update(manager, headset);
        Update(manager, replacement);
        CollectionAssert.AreEqual(new[] { replacement }, manager.additionalCameras);
    }

    [Test]
    public void ManagerChangeMovesOwnedRegistration()
    {
        var next = CreateObject("NextManager").AddComponent<CesiumCameraManager>();
        Update(manager, headset);
        Update(next, headset);
        Assert.That(manager.additionalCameras, Is.Empty);
        CollectionAssert.AreEqual(new[] { headset }, next.additionalCameras);
    }

    [Test]
    public void NullManagerUnregistersOwnedCamera()
    {
        Update(manager, headset);
        Update(null, headset);
        Assert.That(manager.additionalCameras, Is.Empty);
    }

    [Test]
    public void DisableUnregistersOwnedCameraAndIsIdempotent()
    {
        Update(manager, headset);
        Invoke("OnDisable");
        Invoke("OnDisable");
        Assert.That(manager.additionalCameras, Is.Empty);
    }

    [Test]
    public void DestroyedCameraIsRemovedBeforeReplacement()
    {
        Update(manager, headset);
        Object.DestroyImmediate(headset.gameObject);
        Update(manager, null);
        Assert.That(manager.additionalCameras, Is.Empty);
        var replacement = CreateObject("Replacement").AddComponent<Camera>();
        Update(manager, replacement);
        CollectionAssert.AreEqual(new[] { replacement }, manager.additionalCameras);
    }

    private GameObject CreateObject(string name)
    {
        var result = new GameObject(name);
        objects.Add(result);
        return result;
    }

    private void Update(CesiumCameraManager targetManager, Camera camera)
    {
        Invoke("UpdateHeadsetCamera", targetManager, camera);
    }

    private void Invoke(string methodName, params object[] arguments)
    {
        var method = typeof(WorldLookup).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, methodName);
        method.Invoke(lookup, arguments);
    }
}
