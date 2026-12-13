public class Solution 
{
    public int FindPeakElement(int[] nums)
    {
        int left = 0, right = nums.Length - 1;

        while(left <= right)
        {
            int mid = left + ((right - left) >> 1);

            long leftValue = mid - 1 < 0 ? long.MinValue : nums[mid - 1];
            long rightValue = mid + 1 >= nums.Length ? long.MinValue : nums[mid + 1];

            if(leftValue < nums[mid] && nums[mid] > rightValue)
            {
                return mid;
            }

            if(Math.Max(leftValue, rightValue) == leftValue)
            {
                right = mid - 1;
                continue;
            }

            left = mid + 1;
        }

        return right;
    }
}