// Küçük Vulkan katmanı: yazılımsal sürücünün (lavapipe, deviceType=CPU) kendini tümleşik GPU olarak bildirmesini sağlar.
// Unity, CPU türündeki Vulkan aygıtlarını reddettiği için HDRP'yi ekran kartı olmayan makinede çalıştırmak için gerekir.
#include <string.h>
#include <stdlib.h>
#include <vulkan/vulkan.h>
#include <vulkan/vk_layer.h>

#define EXPORT __attribute__((visibility("default")))
static PFN_vkGetInstanceProcAddr next_gipa = NULL;
static PFN_vkGetDeviceProcAddr next_gdpa = NULL;
static PFN_vkGetPhysicalDeviceProperties next_props = NULL;
static PFN_vkGetPhysicalDeviceProperties2 next_props2 = NULL;
static PFN_vkGetPhysicalDeviceProperties2 next_props2khr = NULL;

static void fix(VkPhysicalDeviceProperties *p) {
    if (p->deviceType == VK_PHYSICAL_DEVICE_TYPE_CPU) p->deviceType = VK_PHYSICAL_DEVICE_TYPE_INTEGRATED_GPU;
}
static VKAPI_ATTR void VKAPI_CALL my_props(VkPhysicalDevice pd, VkPhysicalDeviceProperties *p) { next_props(pd, p); fix(p); }
static VKAPI_ATTR void VKAPI_CALL my_props2(VkPhysicalDevice pd, VkPhysicalDeviceProperties2 *p) { next_props2(pd, p); fix(&p->properties); }
static VKAPI_ATTR void VKAPI_CALL my_props2khr(VkPhysicalDevice pd, VkPhysicalDeviceProperties2 *p) { next_props2khr(pd, p); fix(&p->properties); }

static VKAPI_ATTR VkResult VKAPI_CALL my_create_instance(const VkInstanceCreateInfo *ci, const VkAllocationCallbacks *a, VkInstance *inst) {
    VkLayerInstanceCreateInfo *li = (VkLayerInstanceCreateInfo *)ci->pNext;
    while (li && !(li->sType == VK_STRUCTURE_TYPE_LOADER_INSTANCE_CREATE_INFO && li->function == VK_LAYER_LINK_INFO))
        li = (VkLayerInstanceCreateInfo *)li->pNext;
    if (!li) return VK_ERROR_INITIALIZATION_FAILED;
    next_gipa = li->u.pLayerInfo->pfnNextGetInstanceProcAddr;
    li->u.pLayerInfo = li->u.pLayerInfo->pNext;
    PFN_vkCreateInstance create = (PFN_vkCreateInstance)next_gipa(NULL, "vkCreateInstance");
    VkResult r = create(ci, a, inst);
    if (r != VK_SUCCESS) return r;
    next_props = (PFN_vkGetPhysicalDeviceProperties)next_gipa(*inst, "vkGetPhysicalDeviceProperties");
    next_props2 = (PFN_vkGetPhysicalDeviceProperties2)next_gipa(*inst, "vkGetPhysicalDeviceProperties2");
    next_props2khr = (PFN_vkGetPhysicalDeviceProperties2)next_gipa(*inst, "vkGetPhysicalDeviceProperties2KHR");
    return VK_SUCCESS;
}

static VKAPI_ATTR VkResult VKAPI_CALL my_create_device(VkPhysicalDevice pd, const VkDeviceCreateInfo *ci, const VkAllocationCallbacks *a, VkDevice *dev) {
    VkLayerDeviceCreateInfo *li = (VkLayerDeviceCreateInfo *)ci->pNext;
    while (li && !(li->sType == VK_STRUCTURE_TYPE_LOADER_DEVICE_CREATE_INFO && li->function == VK_LAYER_LINK_INFO))
        li = (VkLayerDeviceCreateInfo *)li->pNext;
    if (!li) return VK_ERROR_INITIALIZATION_FAILED;
    PFN_vkGetInstanceProcAddr gipa = li->u.pLayerInfo->pfnNextGetInstanceProcAddr;
    next_gdpa = li->u.pLayerInfo->pfnNextGetDeviceProcAddr;
    li->u.pLayerInfo = li->u.pLayerInfo->pNext;
    PFN_vkCreateDevice create = (PFN_vkCreateDevice)gipa(NULL, "vkCreateDevice");
    return create(pd, ci, a, dev);
}

EXPORT VKAPI_ATTR PFN_vkVoidFunction VKAPI_CALL igpu_GetDeviceProcAddr(VkDevice d, const char *n) {
    if (!strcmp(n, "vkGetDeviceProcAddr")) return (PFN_vkVoidFunction)igpu_GetDeviceProcAddr;
    return next_gdpa ? next_gdpa(d, n) : NULL;
}

EXPORT VKAPI_ATTR PFN_vkVoidFunction VKAPI_CALL igpu_GetInstanceProcAddr(VkInstance i, const char *n) {
    if (!strcmp(n, "vkGetInstanceProcAddr")) return (PFN_vkVoidFunction)igpu_GetInstanceProcAddr;
    if (!strcmp(n, "vkCreateInstance")) return (PFN_vkVoidFunction)my_create_instance;
    if (!strcmp(n, "vkCreateDevice")) return (PFN_vkVoidFunction)my_create_device;
    if (!strcmp(n, "vkGetDeviceProcAddr")) return (PFN_vkVoidFunction)igpu_GetDeviceProcAddr;
    if (!strcmp(n, "vkGetPhysicalDeviceProperties")) return (PFN_vkVoidFunction)my_props;
    if (!strcmp(n, "vkGetPhysicalDeviceProperties2")) return (PFN_vkVoidFunction)my_props2;
    if (!strcmp(n, "vkGetPhysicalDeviceProperties2KHR")) return (PFN_vkVoidFunction)my_props2khr;
    return next_gipa ? next_gipa(i, n) : NULL;
}

EXPORT VKAPI_ATTR VkResult VKAPI_CALL vkNegotiateLoaderLayerInterfaceVersion(VkNegotiateLayerInterface *v) {
    if (v->loaderLayerInterfaceVersion > 2) v->loaderLayerInterfaceVersion = 2;
    v->pfnGetInstanceProcAddr = igpu_GetInstanceProcAddr;
    v->pfnGetDeviceProcAddr = igpu_GetDeviceProcAddr;
    v->pfnGetPhysicalDeviceProcAddr = NULL;
    return VK_SUCCESS;
}
